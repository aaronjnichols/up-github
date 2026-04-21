using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace UnifiedPlatform.WorktreeManager;

internal static partial class WindowsConsoleBootstrap
{
    private const int StdInputHandle = -10;
    private const int StdOutputHandle = -11;
    private const int StdErrorHandle = -12;
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareRead = 0x00000001;
    private const uint FileShareWrite = 0x00000002;
    private const uint OpenExisting = 3;
    private const uint AttachParentProcess = 0xFFFFFFFF;
    private static SafeFileHandle? inputHandle;
    private static SafeFileHandle? outputHandle;
    private static SafeFileHandle? errorHandle;
    private static StreamReader? standardIn;
    private static StreamWriter? standardOut;
    private static StreamWriter? standardError;

    public static bool RequiresInteractiveTerminal()
        => RequiresInteractiveTerminal(Console.IsInputRedirected, Console.IsOutputRedirected, Console.IsErrorRedirected);

    internal static bool RequiresInteractiveTerminal(bool isInputRedirected, bool isOutputRedirected, bool isErrorRedirected)
        => isInputRedirected || isOutputRedirected;

    public static void EnsureConsole()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        if (HasUsableConsoleHandles())
        {
            return;
        }

        try
        {
            FreeConsole();
            if (!AttachConsole(AttachParentProcess))
            {
                AllocConsole();
            }

            RebindStandardHandles();
        }
        catch
        {
        }
    }

    private static bool HasUsableConsoleHandles()
    {
        var inputHandle = GetStdHandle(StdInputHandle);
        var outputHandle = GetStdHandle(StdOutputHandle);

        return IsConsoleHandleUsable(inputHandle) && IsConsoleHandleUsable(outputHandle);
    }

    private static bool IsConsoleHandleUsable(nint handle)
        => handle != IntPtr.Zero
            && handle != new IntPtr(-1)
            && GetConsoleMode(handle, out _);

    private static void RebindStandardHandles()
    {
        inputHandle?.Dispose();
        outputHandle?.Dispose();
        errorHandle?.Dispose();

        inputHandle = CreateFile("CONIN$", GenericRead | GenericWrite, FileShareRead | FileShareWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        outputHandle = CreateFile("CONOUT$", GenericRead | GenericWrite, FileShareRead | FileShareWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        errorHandle = CreateFile("CONOUT$", GenericRead | GenericWrite, FileShareRead | FileShareWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);

        if (inputHandle.IsInvalid || outputHandle.IsInvalid || errorHandle.IsInvalid)
        {
            return;
        }

        SetStdHandle(StdInputHandle, inputHandle.DangerousGetHandle());
        SetStdHandle(StdOutputHandle, outputHandle.DangerousGetHandle());
        SetStdHandle(StdErrorHandle, errorHandle.DangerousGetHandle());

        standardIn = new StreamReader(new FileStream(inputHandle, FileAccess.Read));
        standardOut = new StreamWriter(new FileStream(outputHandle, FileAccess.Write)) { AutoFlush = true };
        standardError = new StreamWriter(new FileStream(errorHandle, FileAccess.Write)) { AutoFlush = true };

        Console.SetIn(standardIn);
        Console.SetOut(standardOut);
        Console.SetError(standardError);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AllocConsole();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeConsole();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(uint dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetStdHandle(int nStdHandle, nint handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetConsoleMode(nint hConsoleHandle, out uint lpMode);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        nint lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        nint hTemplateFile);
}
