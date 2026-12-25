#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Zurbax.View
{
    /// <summary>
    /// The few functions of steam_api64.dll the game uses, straight from the plain C list in Valve's SDK
    /// (steam_api_flat.h, version 1.65). The file itself is Valve's and is not in this repository: every developer
    /// adds their own with ZURBAX > Add Steam.
    /// </summary>
    internal static class SteamNative
    {
        private const string Dll = "steam_api64";
        private const CallingConvention C = CallingConvention.Cdecl;

        /// <summary>On Windows numbers of eight bytes start at a multiple of eight. Elsewhere four is enough.</summary>
        public static readonly bool Wide = Environment.OSVersion.Platform == PlatformID.Win32NT;

        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_InitFlat(byte[] why);
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_Shutdown();
        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_GetHSteamPipe();
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_ManualDispatch_Init();
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_ManualDispatch_RunFrame(int pipe);
        [DllImport(Dll, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ManualDispatch_GetNextCallback(int pipe, IntPtr message);
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_ManualDispatch_FreeLastCallback(int pipe);
        [DllImport(Dll, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ManualDispatch_GetAPICallResult(int pipe, ulong call, IntPtr into, int size, int kind, [MarshalAs(UnmanagedType.I1)] out bool failed);

        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamUser_v023();
        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamFriends_v018();
        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamUtils_v011();
        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamMatchmaking_v009();
        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamNetworkingMessages_SteamAPI_v002();
        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamNetworkingUtils_SteamAPI_v004();

        // Who you are, and the microphone.
        [DllImport(Dll, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamUser_BLoggedOn(IntPtr user);
        [DllImport(Dll, CallingConvention = C)] public static extern ulong SteamAPI_ISteamUser_GetSteamID(IntPtr user);
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_ISteamUser_StartVoiceRecording(IntPtr user);
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_ISteamUser_StopVoiceRecording(IntPtr user);
        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_ISteamUser_GetVoice(IntPtr user, [MarshalAs(UnmanagedType.I1)] bool packed, byte[] into, uint size, out uint got, [MarshalAs(UnmanagedType.I1)] bool raw, IntPtr rawInto, uint rawSize, IntPtr rawGot, uint rawRate);
        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_ISteamUser_DecompressVoice(IntPtr user, byte[] packed, uint count, byte[] into, uint size, out uint got, uint rate);
        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr SteamAPI_ISteamFriends_GetPersonaName(IntPtr friends);
        [DllImport(Dll, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamUtils_InitFilterText(IntPtr utils, uint options);
        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_ISteamUtils_FilterText(IntPtr utils, int context, ulong from, byte[] text, byte[] into, uint size);

        // Rooms. Steam calls them lobbies.
        [DllImport(Dll, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_RequestLobbyList(IntPtr rooms);
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_ISteamMatchmaking_AddRequestLobbyListStringFilter(IntPtr rooms, byte[] key, byte[] value, int compare);
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_ISteamMatchmaking_AddRequestLobbyListDistanceFilter(IntPtr rooms, int distance);
        [DllImport(Dll, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_GetLobbyByIndex(IntPtr rooms, int i);
        [DllImport(Dll, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_CreateLobby(IntPtr rooms, int kind, int max);
        [DllImport(Dll, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_JoinLobby(IntPtr rooms, ulong room);
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_ISteamMatchmaking_LeaveLobby(IntPtr rooms, ulong room);
        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_ISteamMatchmaking_GetNumLobbyMembers(IntPtr rooms, ulong room);
        [DllImport(Dll, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_GetLobbyMemberByIndex(IntPtr rooms, ulong room, int i);
        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_ISteamMatchmaking_GetLobbyMemberLimit(IntPtr rooms, ulong room);
        [DllImport(Dll, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_GetLobbyOwner(IntPtr rooms, ulong room);
        [DllImport(Dll, CallingConvention = C)] public static extern IntPtr SteamAPI_ISteamMatchmaking_GetLobbyData(IntPtr rooms, ulong room, byte[] key);
        [DllImport(Dll, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamMatchmaking_SetLobbyData(IntPtr rooms, ulong room, byte[] key, byte[] value);

        // Messages between players, through Valve's own network: nobody gets to see anybody's address.
        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingMessages_SendMessageToUser(IntPtr net, byte[] who, byte[] data, uint count, int how, int channel);
        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingMessages_ReceiveMessagesOnChannel(IntPtr net, int channel, IntPtr[] into, int max);
        [DllImport(Dll, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamNetworkingMessages_AcceptSessionWithUser(IntPtr net, byte[] who);
        [DllImport(Dll, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamNetworkingMessages_CloseSessionWithUser(IntPtr net, byte[] who);
        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingMessages_GetSessionConnectionInfo(IntPtr net, byte[] who, IntPtr info, byte[] status);
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_SteamNetworkingMessage_t_Release(IntPtr message);
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_ISteamNetworkingUtils_InitRelayNetworkAccess(IntPtr utils);
        [DllImport(Dll, CallingConvention = C)] public static extern float SteamAPI_ISteamNetworkingUtils_GetLocalPingLocation(IntPtr utils, byte[] place);
        [DllImport(Dll, CallingConvention = C)] public static extern void SteamAPI_ISteamNetworkingUtils_ConvertPingLocationToString(IntPtr utils, byte[] place, byte[] into, int size);
        [DllImport(Dll, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamNetworkingUtils_ParsePingLocationString(IntPtr utils, byte[] text, byte[] place);
        [DllImport(Dll, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingUtils_EstimatePingTimeFromLocalHost(IntPtr utils, byte[] place);

        /// <summary>Text the way Steam wants it: UTF-8 with a nought at the end.</summary>
        public static byte[] Out(string s) { byte[] b = Encoding.UTF8.GetBytes(s ?? ""); Array.Resize(ref b, b.Length + 1); return b; }
        public static string In(byte[] b) { int n = Array.IndexOf(b, (byte)0); return Encoding.UTF8.GetString(b, 0, n < 0 ? b.Length : n); }
        public static string In(IntPtr p)
        {
            if (p == IntPtr.Zero) return ""; int n = 0; while (n < 8192 && Marshal.ReadByte(p, n) != 0) n++;
            var b = new byte[n]; Marshal.Copy(p, b, 0, n); return Encoding.UTF8.GetString(b);
        }
    }
}
#endif
