using System.Collections.Generic;
using Zurbax.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using N3 = System.Numerics.Vector3;
using PlayerInput = Zurbax.Core.PlayerInput;

namespace Zurbax.View
{
    /// <summary>
    /// The player's real head and hands, or a mouse and keyboard when there is no headset. It only reads devices and
    /// moves the camera: what the hands do to the body is ApeMotor's business.
    /// </summary>
    public sealed class Rig
    {
        public readonly Camera Cam;
        public readonly Transform Eye;
        /// <summary>How the hands are turned, in world space.</summary>
        public readonly Quaternion[] HandRot = { Quaternion.identity, Quaternion.identity };
        public bool Vr { get; private set; }
        public bool Demo { get; private set; }
        /// <summary>Seconds the "go back to the lobby" button has been held.</summary>
        public float Leaving { get; private set; }
        /// <summary>True on the frame the owner menu was asked for: X on the left hand, or M.</summary>
        public bool Menu { get; private set; }
        /// <summary>True for a moment after a turn, for the comfort vignette.</summary>
        public float Turned;

        private readonly InputAction _headPos, _headRot, _stick, _leave, _menu;
        private readonly InputAction[] _pos = new InputAction[2], _aim = new InputAction[2], _grip = new InputAction[2], _pull = new InputAction[2];
        private readonly List<XRDisplaySubsystem> _displays = new List<XRDisplaySubsystem>();
        private readonly List<XRInputSubsystem> _inputs = new List<XRInputSubsystem>();
        private readonly ArmDriver _arms = new ArmDriver();
        private Autopilot _pilot;
        private Hunter _hunter;
        private ApeMotor _motor;
        private Vector3 _usedHead, _head, _lastHead;
        private Quaternion _headTurn = Quaternion.identity;
        private readonly Vector3[] _hand = new Vector3[2];
        private readonly Quaternion[] _hold = { Quaternion.identity, Quaternion.identity };
        private bool _placed, _recentre, _turning, _menuHeld;
        private float _yaw, _pitch, _reach, _nextLook;
        private int _pilotRoom = -1;

        public Rig()
        {
            var o = new GameObject("Eyes") { tag = "MainCamera" };
            Object.DontDestroyOnLoad(o);
            Eye = o.transform; Cam = o.AddComponent<Camera>(); o.AddComponent<AudioListener>();
            Cam.nearClipPlane = 0.03f; Cam.farClipPlane = 400f; Cam.fieldOfView = 80f; Cam.allowHDR = false; Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = Color.black;

            InputAction New(string binding, InputActionType type = InputActionType.PassThrough, string control = null)
            {
                var a = new InputAction(type: type, expectedControlType: control); a.AddBinding(binding); a.Enable(); return a;
            }
            _headPos = New("<XRHMD>/centerEyePosition", control: "Vector3"); _headRot = New("<XRHMD>/centerEyeRotation", control: "Quaternion");
            for (int i = 0; i < 2; i++)
            {
                string c = i == 0 ? "<XRController>{LeftHand}/" : "<XRController>{RightHand}/";
                _pos[i] = New(c + "devicePosition", control: "Vector3"); _aim[i] = New(c + "pointerRotation", control: "Quaternion");
                _grip[i] = New(c + "{GripButton}", InputActionType.Button); _pull[i] = New(c + "{TriggerButton}", InputActionType.Button);
            }
            _stick = New("<XRController>{RightHand}/{Primary2DAxis}", control: "Vector2");
            _leave = New("<XRController>/{SecondaryButton}", InputActionType.Button);
            _menu = New("<XRController>{LeftHand}/{PrimaryButton}", InputActionType.Button);
            InputSystem.onAfterUpdate += JustBeforeDrawing;
        }

        public void Free()
        {
            InputSystem.onAfterUpdate -= JustBeforeDrawing;
            foreach (InputAction a in new[] { _headPos, _headRot, _stick, _leave, _menu, _pos[0], _pos[1], _aim[0], _aim[1], _grip[0], _grip[1], _pull[0], _pull[1] }) a.Dispose();
        }

        private void LookForHeadset()
        {
            if (Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + 0.5f;
            SubsystemManager.GetSubsystems(_displays); bool on = false;
            foreach (XRDisplaySubsystem d in _displays) on |= d.running;
            if (on == Vr) return;
            Vr = on; _placed = false;
            if (!on) { Eye.localRotation = Quaternion.identity; return; }
            Cursor.lockState = CursorLockMode.None; Demo = false;
            SubsystemManager.GetSubsystems(_inputs);
            foreach (XRInputSubsystem s in _inputs) { s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor); s.trackingOriginUpdated += _ => _recentre = true; }
            // Saves a lot of pixels at the edges, where a headset's lenses blur them anyway. Does nothing where it is unsupported.
            foreach (XRDisplaySubsystem d in _displays) d.foveatedRenderingLevel = 0.6f;
        }

        private void ReadDevices()
        {
            _head = _headPos.ReadValue<Vector3>(); Quaternion q = _headRot.ReadValue<Quaternion>(); _headTurn = Good(q) ? q : Quaternion.identity;
            for (int i = 0; i < 2; i++)
            {
                _hand[i] = _pos[i].ReadValue<Vector3>();
                Quaternion a = _aim[i].ReadValue<Quaternion>(); if (Good(a)) _hold[i] = a;
            }
        }

        private static bool Good(Quaternion q) => q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w > 0.5f;

        /// <summary>What the player is doing this frame, in the form the game wants.</summary>
        public PlayerInput Read(Core.Game game, float dt)
        {
            LookForHeadset();
            _motor = game.Sim.Me.Motor;
            Turned = Mathf.Max(0, Turned - dt);
            return Vr ? ReadHeadset(game, dt) : ReadKeyboard(game, dt);
        }

        private PlayerInput ReadHeadset(Core.Game game, float dt)
        {
            ReadDevices();
            Ape me = game.Sim.Me;
            bool here = _head != Vector3.zero;
            // Putting the headset on, or recentring it, moves the real head but must not move the ape.
            bool jumped = _placed && (_recentre || (_head - _lastHead).magnitude > 0.7f);
            if (here && (!_placed || jumped)) Settle(me);
            _lastHead = _head;

            float x = _stick.ReadValue<Vector2>().x; int step = game.Me.SnapTurn;
            if (step <= 0) { if (Mathf.Abs(x) > 0.2f) { _motor.Turn(x * 130f * dt); Turned = 0.15f; } }
            else if (Mathf.Abs(x) > 0.7f) { if (!_turning) { _motor.Turn(Mathf.Sign(x) * step); Turned = 0.15f; } _turning = true; }
            else if (Mathf.Abs(x) < 0.4f) _turning = false;

            Leaving = _leave.IsPressed() ? Leaving + dt : 0; bool menu = _menu.IsPressed(); Menu = menu && !_menuHeld; _menuHeld = menu;
            _usedHead = _head;
            return new PlayerInput
            {
                Pose = Pose(), Aim = Art.N(Yaw * _hold[1] * Vector3.forward),
                Dive = _pull[1].IsPressed(), Super = _pull[0].IsPressed(), GripL = _grip[0].IsPressed(), GripR = _grip[1].IsPressed()
            };
        }

        /// <summary>Follows the real head while there is no ape to follow yet.</summary>
        public void Wait()
        {
            _motor = null; LookForHeadset();
            if (Vr) { ReadDevices(); Eye.SetPositionAndRotation(_head, _headTurn); }
        }

        private Quaternion Yaw => Quaternion.Euler(0, _motor.RigYaw, 0);

        private ApeInput Pose() => new ApeInput { Head = Art.N(_head), Left = Art.N(_hand[0]), Right = Art.N(_hand[1]), Look = Art.N(Yaw * _headTurn * Vector3.forward) };

        private void Settle(Ape me)
        {
            Vector3 f = _headTurn * Vector3.forward; f.y = 0;
            float real = f.sqrMagnitude > 1e-4f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : 0, want = M.YawOf(M.Flat(me.Look));
            N3 v = _motor.Velocity;
            _motor.Teleport(_motor.Head, Mathf.DeltaAngle(real, want), Pose());
            _motor.Velocity = v; _placed = true; _recentre = false;
        }

        // ---------------------------------------------------------------- no headset

        private PlayerInput ReadKeyboard(Core.Game game, float dt)
        {
            Keyboard k = Keyboard.current; Mouse m = Mouse.current; Ape me = game.Sim.Me;
            if (k == null || m == null) return new PlayerInput { Pose = _arms.Step(_motor, null, me.Look, dt), Aim = me.Look };
            if (k.tKey.wasPressedThisFrame) Demo = !Demo;
            Menu = k.mKey.wasPressedThisFrame;
            if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            Leaving = k.backspaceKey.isPressed ? Leaving + dt : 0;
            bool locked = Cursor.lockState == CursorLockMode.Locked, click = m.leftButton.wasPressedThisFrame;
            if (_pilotRoom != game.RoomNumber) { _pilotRoom = game.RoomNumber; _pilot = new Autopilot(); _hunter = new Hunter(); _yaw = M.YawOf(M.Flat(me.Look)); _pitch = 0; }

            if (Demo && game.Phase == Phase.Stage)
            {
                bool monster = game.Mode == Mode.Monster; PlayerInput auto = monster ? _hunter.Step(game.Sim, dt) : _pilot.Step(game.Sim, dt);
                N3 go = monster ? auto.Pose.Look : M.Flat(me.Vel).LengthSquared() > 1 ? me.Vel : me.Look;
                _yaw = Mathf.LerpAngle(_yaw, M.YawOf(M.Flat(go)), dt * 3f); _pitch = Mathf.Lerp(_pitch, 8f, dt * 2f);
                return auto;
            }
            if (!locked && click) { Cursor.lockState = CursorLockMode.Locked; click = false; }
            if (locked) { Vector2 d = m.delta.ReadValue() * 0.09f; _yaw += d.x; _pitch = Mathf.Clamp(_pitch - d.y, -85, 85); }

            Quaternion look = Quaternion.Euler(_pitch, _yaw, 0); N3 f = Art.N(look * Vector3.forward), flat = Art.N(Quaternion.Euler(0, _yaw, 0) * Vector3.forward), side = new N3(flat.Z, 0, -flat.X);
            N3 walk = flat * ((k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)) + side * ((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0));
            bool leap = k.spaceKey.isPressed, super = k.leftShiftKey.isPressed; N3? push = null;
            if (leap) push = M.Norm(walk, N3.Zero) * (super ? 8f : 4.6f) + M.Up * (super ? 7.5f : 5.6f);
            else if (walk.LengthSquared() > 0.1f) push = M.Norm(walk, flat) * 3.4f + M.Up * 1.7f;
            ApeInput pose = _arms.Step(_motor, push, f, dt, super && leap);

            // F reaches out and grabs. Keep holding and the hands pull back and apart, which is all it takes.
            _reach = k.fKey.isPressed ? _reach + dt : 0;
            if (_reach > 0)
            {
                float pull = Mathf.Clamp01((_reach - 0.35f) / 1.1f), far = Mathf.Lerp(0.3f, 0.78f, Mathf.Clamp01(_reach / 0.2f)) - pull * 0.45f;
                N3 up = Art.N(look * Vector3.up); System.Numerics.Quaternion back = M.Yaw(-_motor.RigYaw);
                pose.Left = M.Rotate(back, f * far - side * (0.1f + pull * 0.5f) + up * pull * 0.1f); pose.Right = M.Rotate(back, f * far + side * (0.1f + pull * 0.5f) - up * pull * 0.1f);
            }

            bool dive = locked && m.leftButton.isPressed;
            if (click && locked)
            {
                Pad on = null; float near = 6f;
                foreach (Pad p in game.Pads)
                {
                    float n = N3.Dot(f, p.Normal); if (n > -0.05f || p.Hidden) continue;
                    float t = N3.Dot(p.Pos - me.Head, p.Normal) / n; if (t < 0 || t > near || !p.Hit(me.Head + f * t)) continue;
                    // What is pressed stands a little in front of the board it is on.
                    if (p.Touchable) { on = p; near = t; } else if (t + 0.06f < near) { on = null; near = t + 0.06f; }
                }
                if (on != null) { if (on.Kind == PadKind.Keys) game.Type(on.KeyUnder(me.Head + f * near)); else game.Press(on.Id); dive = false; _held = true; }
            }
            if (!m.leftButton.isPressed) _held = false;
            for (int i = 0; i < 2; i++) HandRot[i] = look * Quaternion.Euler(20, 0, i == 0 ? 30 : -30);
            bool grab = _reach > 0.18f;
            return new PlayerInput { Pose = pose, Aim = f, Dive = dive && !_held, Super = super, GripL = grab, GripR = grab };
        }

        private bool _held;

        // ---------------------------------------------------------------- camera

        /// <summary>Puts the eyes where the ape's are. Called after the game has moved.</summary>
        public void Follow()
        {
            if (_motor == null) return;
            if (!Vr) { Eye.SetPositionAndRotation(Art.V(_motor.Head), Quaternion.Euler(_pitch, _yaw, 0)); return; }
            Eye.SetPositionAndRotation(Art.V(_motor.Head) + Yaw * (_head - _usedHead), Yaw * _headTurn);
            // Holding a controller upright leaves the palm facing sideways, so the hand is rolled to match.
            for (int i = 0; i < 2; i++) HandRot[i] = Yaw * _hold[i] * Quaternion.Euler(0, 0, i == 0 ? 80 : -80);
        }

        /// <summary>Uses the very latest headset position, a few milliseconds before the picture is drawn.</summary>
        private void JustBeforeDrawing()
        {
            if (!Vr || InputState.currentUpdateType != InputUpdateType.BeforeRender) return;
            if (_motor == null) { ReadDevices(); Eye.SetPositionAndRotation(_head, _headTurn); return; }
            if (!_placed) return;
            ReadDevices();
            if ((_head - _usedHead).sqrMagnitude < 0.09f) Follow();
        }

        public void Buzz(int hand, float strength, float seconds)
        {
            if (!Vr || strength <= 0.01f) return;
            if (InputSystem.GetDevice<UnityEngine.InputSystem.XR.XRController>(hand == 0 ? UnityEngine.InputSystem.CommonUsages.LeftHand : UnityEngine.InputSystem.CommonUsages.RightHand) is XRControllerWithRumble r)
                r.SendImpulse(Mathf.Clamp01(strength), seconds);
        }

        public void BuzzBoth(float strength, float seconds) { Buzz(0, strength, seconds); Buzz(1, strength, seconds); }
    }
}
