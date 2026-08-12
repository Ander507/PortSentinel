using System.Net;
using System.Runtime.InteropServices;

namespace PortSentinel.Native;

internal static class IpHlpApi
{
    private const int AfInet = 2;
    private const int AfInet6 = 23;
    private const int TcpTableOwnerPidAll = 5;
    private const int MibTcpStateListen = 2;

    [DllImport("iphlpapi.dll", SetLastError = true)]
    private static extern uint GetExtendedTcpTable(
        IntPtr pTcpTable,
        ref int dwSize,
        bool sort,
        int ipVersion,
        int tblClass,
        uint reserved);

    [StructLayout(LayoutKind.Sequential)]
    private struct MibTcpRowOwnerPid
    {
        public uint State;
        public uint LocalAddr;
        public uint LocalPort;
        public uint RemoteAddr;
        public uint RemotePort;
        public uint OwningProcess;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MibTcp6RowOwnerPid
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] LocalAddr;

        public uint LocalScopeId;
        public uint LocalPort;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] RemoteAddr;

        public uint RemoteScopeId;
        public uint RemotePort;
        public uint State;
        public uint OwningProcess;
    }

    public static Dictionary<string, int> GetListeningPidMap()
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        CollectIPv4(map);
        CollectIPv6(map);
        return map;
    }

    public static Dictionary<int, int> GetListeningPortPidMap()
    {
        var map = new Dictionary<int, int>();
        foreach (var (key, pid) in GetListeningPidMap())
        {
            var portPart = key.Split(':').LastOrDefault();
            if (int.TryParse(portPart, out var port) && !map.ContainsKey(port))
            {
                map[port] = pid;
            }
        }

        return map;
    }

    private static void CollectIPv4(Dictionary<string, int> map)
    {
        var rowSize = Marshal.SizeOf<MibTcpRowOwnerPid>();
        var size = 0;
        _ = GetExtendedTcpTable(IntPtr.Zero, ref size, true, AfInet, TcpTableOwnerPidAll, 0);

        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            var result = GetExtendedTcpTable(buffer, ref size, true, AfInet, TcpTableOwnerPidAll, 0);
            if (result != 0)
            {
                return;
            }

            var count = Marshal.ReadInt32(buffer);
            var rowPtr = IntPtr.Add(buffer, 4);

            for (var i = 0; i < count; i++)
            {
                var row = Marshal.PtrToStructure<MibTcpRowOwnerPid>(rowPtr);
                rowPtr = IntPtr.Add(rowPtr, rowSize);

                if (row.State != MibTcpStateListen)
                {
                    continue;
                }

                var port = DecodePort(row.LocalPort);
                var address = new IPAddress(row.LocalAddr);
                map[BuildKey(address, port)] = (int)row.OwningProcess;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static void CollectIPv6(Dictionary<string, int> map)
    {
        var rowSize = Marshal.SizeOf<MibTcp6RowOwnerPid>();
        var size = 0;
        _ = GetExtendedTcpTable(IntPtr.Zero, ref size, true, AfInet6, TcpTableOwnerPidAll, 0);

        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            var result = GetExtendedTcpTable(buffer, ref size, true, AfInet6, TcpTableOwnerPidAll, 0);
            if (result != 0)
            {
                return;
            }

            var count = Marshal.ReadInt32(buffer);
            var rowPtr = IntPtr.Add(buffer, 4);

            for (var i = 0; i < count; i++)
            {
                var row = Marshal.PtrToStructure<MibTcp6RowOwnerPid>(rowPtr);
                rowPtr = IntPtr.Add(rowPtr, rowSize);

                if (row.State != MibTcpStateListen)
                {
                    continue;
                }

                var port = DecodePort(row.LocalPort);
                var address = new IPAddress(row.LocalAddr, row.LocalScopeId);
                map[BuildKey(address, port)] = (int)row.OwningProcess;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static int DecodePort(uint portNetworkOrder) =>
        ((int)(portNetworkOrder >> 8) & 0xFF) | ((int)(portNetworkOrder & 0xFF) << 8);

    private static string BuildKey(IPAddress address, int port) =>
        $"{address}:{port}";
}
