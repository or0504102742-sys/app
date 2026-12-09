using System.ComponentModel;
using System.Runtime.InteropServices;
using GalaxyBudsStudio.Protocol;

namespace GalaxyBudsStudio.Services;

public sealed record BluetoothDeviceEntry(string Name, ulong Address)
{
    public string AddressText => BluetoothRfcommClient.FormatAddress(Address);
    public override string ToString() => $"{Name}  ·  {AddressText}";
}

public sealed class BluetoothRfcommClient : IDisposable
{
    private const int AfBth = 32;
    private const int SockStream = 1;
    private const int BthProtoRfcomm = 3;
    private const ushort WsaVersion = 0x0202;
    private const int SocketError = -1;
    private IntPtr _socket = IntPtr.Zero;
    private static int _winsockStarted;
    public event Action<BudsTelemetryStatus>? BatteryUpdated;

    [StructLayout(LayoutKind.Sequential)]
    private struct SockAddrBth
    {
        public ushort AddressFamily;
        public ulong BluetoothAddress;
        public Guid ServiceClassId;
        public uint Port;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SystemTime
    {
        public ushort Year, Month, DayOfWeek, Day, Hour, Minute, Second, Milliseconds;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct BluetoothDeviceInfo
    {
        public uint Size;
        public ulong Address;
        public uint ClassOfDevice;
        [MarshalAs(UnmanagedType.Bool)] public bool Connected;
        [MarshalAs(UnmanagedType.Bool)] public bool Remembered;
        [MarshalAs(UnmanagedType.Bool)] public bool Authenticated;
        public SystemTime LastSeen;
        public SystemTime LastUsed;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string Name;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BluetoothDeviceSearchParams
    {
        public uint Size;
        public int ReturnAuthenticated;
        public int ReturnRemembered;
        public int ReturnUnknown;
        public int ReturnConnected;
        public int IssueInquiry;
        public byte TimeoutMultiplier;
        public IntPtr Radio;
    }

    [DllImport("bthprops.cpl", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr BluetoothFindFirstDevice(ref BluetoothDeviceSearchParams search, ref BluetoothDeviceInfo info);

    [DllImport("bthprops.cpl", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BluetoothFindNextDevice(IntPtr findHandle, ref BluetoothDeviceInfo info);

    [DllImport("bthprops.cpl", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BluetoothFindDeviceClose(IntPtr findHandle);

    [DllImport("Ws2_32.dll", EntryPoint = "WSAStartup", SetLastError = true)]
    private static extern int WSAStartup(ushort version, IntPtr data);

    [DllImport("Ws2_32.dll", EntryPoint = "WSACleanup", SetLastError = true)]
    private static extern int WSACleanup();

    [DllImport("Ws2_32.dll", EntryPoint = "WSASocketW", SetLastError = true)]
    private static extern IntPtr WSASocket(int af, int type, int protocol, IntPtr protocolInfo, uint group, uint flags);

    [DllImport("Ws2_32.dll", EntryPoint = "connect", SetLastError = true)]
    private static extern int ConnectSocket(IntPtr socket, ref SockAddrBth address, int addressLength);

    [DllImport("Ws2_32.dll", EntryPoint = "send", SetLastError = true)]
    private static extern int SendSocket(IntPtr socket, byte[] buffer, int length, int flags);

    [DllImport("Ws2_32.dll", EntryPoint = "recv", SetLastError = true)]
    private static extern int ReceiveSocket(IntPtr socket, byte[] buffer, int length, int flags);

    [DllImport("Ws2_32.dll", EntryPoint = "closesocket", SetLastError = true)]
    private static extern int CloseSocket(IntPtr socket);

    [DllImport("Ws2_32.dll", EntryPoint = "WSAGetLastError")]
    private static extern int WSAGetLastError();

    public static IReadOnlyList<BluetoothDeviceEntry> FindPairedDevices()
    {
        var result = new List<BluetoothDeviceEntry>();
        var search = new BluetoothDeviceSearchParams
        {
            Size = (uint)Marshal.SizeOf<BluetoothDeviceSearchParams>(),
            ReturnAuthenticated = 1,
            ReturnRemembered = 1,
            ReturnConnected = 1,
            ReturnUnknown = 0,
            IssueInquiry = 0,
            TimeoutMultiplier = 2,
            Radio = IntPtr.Zero
        };

        var info = new BluetoothDeviceInfo
        {
            Size = (uint)Marshal.SizeOf<BluetoothDeviceInfo>(),
            Name = string.Empty
        };

        var handle = BluetoothFindFirstDevice(ref search, ref info);
        if (handle == IntPtr.Zero || handle == new IntPtr(-1))
        {
            var error = Marshal.GetLastWin32Error();
            if (error == 1168) return result;
            throw new Win32Exception(error, "לא ניתן לקרוא התקני Bluetooth מצומדים.");
        }

        try
        {
            do
            {
                if (info.Authenticated || info.Remembered || info.Connected)
                {
                    var name = string.IsNullOrWhiteSpace(info.Name) ? "Bluetooth device" : info.Name.Trim();
                    if (!result.Any(d => d.Address == info.Address))
                        result.Add(new BluetoothDeviceEntry(name, info.Address));
                }

                info.Size = (uint)Marshal.SizeOf<BluetoothDeviceInfo>();
            }
            while (BluetoothFindNextDevice(handle, ref info));
        }
        finally
        {
            BluetoothFindDeviceClose(handle);
        }

        return result.OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    public static string FormatAddress(ulong address)
    {
        var bytes = Enumerable.Range(0, 6)
            .Select(i => (byte)((address >> ((5 - i) * 8)) & 0xFF));
        return string.Join(":", bytes.Select(b => b.ToString("X2")));
    }

    public void Connect(ulong address, Guid serviceId)
    {
        Disconnect();
        EnsureWinsock();

        _socket = WSASocket(AfBth, SockStream, BthProtoRfcomm, IntPtr.Zero, 0, 0);
        if (_socket == IntPtr.Zero || _socket == new IntPtr(-1))
        {
            _socket = IntPtr.Zero;
            throw new Win32Exception(WSAGetLastError(), "לא ניתן לפתוח ערוץ Bluetooth RFCOMM.");
        }

        var endpoint = new SockAddrBth
        {
            AddressFamily = AfBth,
            BluetoothAddress = address,
            ServiceClassId = serviceId,
            Port = 0
        };

        if (ConnectSocket(_socket, ref endpoint, Marshal.SizeOf<SockAddrBth>()) == SocketError)
        {
            var error = WSAGetLastError();
            Disconnect();
            throw new Win32Exception(error, $"החיבור לשירות האוזניות נכשל (שגיאת Bluetooth {error}). ודא שהאוזניות מצומדות ואינן מחוברות לאפליקציה אחרת.");
        }

        var connectedSocket = _socket;
        _ = Task.Run(() => ReceiveLoop(connectedSocket));
    }

    private void ReceiveLoop(IntPtr socket)
    {
        var parser = new Buds3FeStreamParser();
        var buffer = new byte[2048];
        while (socket != IntPtr.Zero && socket == _socket)
        {
            var count = ReceiveSocket(socket, buffer, buffer.Length, 0);
            if (count <= 0) break;
            foreach (var status in parser.Feed(buffer.AsSpan(0, count)))
                BatteryUpdated?.Invoke(status);
        }
    }

    public void Send(byte[] bytes)
    {
        if (_socket == IntPtr.Zero) throw new InvalidOperationException("אין חיבור Bluetooth פעיל.");
        var sent = 0;
        while (sent < bytes.Length)
        {
            var count = SendSocket(_socket, bytes, bytes.Length - sent, 0);
            if (count <= 0)
                throw new Win32Exception(WSAGetLastError(), "שליחת הפקודה לאוזניות נכשלה.");
            sent += count;
        }
    }

    public bool IsConnected => _socket != IntPtr.Zero;

    public void Disconnect()
    {
        if (_socket != IntPtr.Zero)
        {
            CloseSocket(_socket);
            _socket = IntPtr.Zero;
        }
    }

    private static void EnsureWinsock()
    {
        if (Interlocked.CompareExchange(ref _winsockStarted, 1, 0) != 0) return;
        var data = Marshal.AllocHGlobal(512);
        try
        {
            var result = WSAStartup(WsaVersion, data);
            if (result != 0)
            {
                Interlocked.Exchange(ref _winsockStarted, 0);
                throw new Win32Exception(result, "אתחול Bluetooth ב-Windows נכשל.");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(data);
        }
    }

    public void Dispose() => Disconnect();
}
