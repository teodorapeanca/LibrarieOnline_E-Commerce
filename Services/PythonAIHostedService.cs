
using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace LibrarieOnline.Services
{
    public class PythonAIHostedService : BackgroundService
    {
        private readonly ILogger<PythonAIHostedService> _logger;

        private Process? _pythonProcess;

        private IntPtr _jobHandle = IntPtr.Zero;

        private readonly string _workingDirectory =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.UserProfile),
                "LibrarieOnlineAI");

        private const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE =
            0x00002000;

        private const int JobObjectExtendedLimitInformation = 9;

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize;
            public UIntPtr MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IO_COUNTERS
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION
                BasicLimitInformation;

            public IO_COUNTERS IoInfo;

            public UIntPtr ProcessMemoryLimit;
            public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed;
            public UIntPtr PeakJobMemoryUsed;
        }

        [DllImport(
            "kernel32.dll",
            CharSet = CharSet.Unicode,
            SetLastError = true)]
        private static extern IntPtr CreateJobObject(
            IntPtr lpJobAttributes,
            string? lpName);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetInformationJobObject(
            IntPtr hJob,
            int jobObjectInfoClass,
            IntPtr lpJobObjectInfo,
            uint cbJobObjectInfoLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AssignProcessToJobObject(
            IntPtr hJob,
            IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(
            IntPtr hObject);

        public PythonAIHostedService(
            ILogger<PythonAIHostedService> logger)
        {
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            await Task.Yield();

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        bool isRunning =
                            await IsServerRunningAsync(stoppingToken);

                        if (!isRunning)
                        {
                            if (_pythonProcess == null ||
                                _pythonProcess.HasExited)
                            {
                                StopPythonServer();

                                StartPythonServer();
                            }
                        }
                    }
                    catch (OperationCanceledException)
                        when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Eroare la verificarea serviciului AI.");
                    }

                    await Task.Delay(
                        TimeSpan.FromSeconds(10),
                        stoppingToken);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                // Aplicatia se opreste normal.
            }
            finally
            {
                StopPythonServer();
            }
        }

        private async Task<bool> IsServerRunningAsync(
            CancellationToken stoppingToken)
        {
            try
            {
                using var client = new TcpClient();

                using var timeout =
                    CancellationTokenSource.CreateLinkedTokenSource(
                        stoppingToken);

                timeout.CancelAfter(
                    TimeSpan.FromSeconds(2));

                await client.ConnectAsync(
                    "127.0.0.1",
                    8000,
                    timeout.Token);

                return client.Connected;
            }
            catch (SocketException)
            {
                return false;
            }
            catch (OperationCanceledException)
                when (!stoppingToken.IsCancellationRequested)
            {
                return false;
            }
        }

        private void CreatePythonJob()
        {
            _jobHandle = CreateJobObject(
                IntPtr.Zero,
                null);

            if (_jobHandle == IntPtr.Zero)
            {
                throw new InvalidOperationException(
                    "Job Object nu a putut fi creat. " +
                    $"Cod Windows: {Marshal.GetLastWin32Error()}");
            }

            var information =
                new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();

            information.BasicLimitInformation.LimitFlags =
                JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;

            int length = Marshal.SizeOf<
                JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();

            IntPtr pointer = Marshal.AllocHGlobal(length);

            try
            {
                Marshal.StructureToPtr(
                    information,
                    pointer,
                    false);

                bool success = SetInformationJobObject(
                    _jobHandle,
                    JobObjectExtendedLimitInformation,
                    pointer,
                    (uint)length);

                if (!success)
                {
                    throw new InvalidOperationException(
                        "Job Object nu a putut fi configurat. " +
                        $"Cod Windows: {Marshal.GetLastWin32Error()}");
                }
            }
            catch
            {
                CloseHandle(_jobHandle);

                _jobHandle = IntPtr.Zero;

                throw;
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        private void StartPythonServer()
        {
            string pythonPath = Path.Combine(
                _workingDirectory,
                ".venv",
                "Scripts",
                "python.exe");

            string mainPath = Path.Combine(
                _workingDirectory,
                "main.py");

            if (!File.Exists(pythonPath))
            {
                _logger.LogError(
                    "Executabilul Python nu exista: {Path}",
                    pythonPath);

                return;
            }

            if (!File.Exists(mainPath))
            {
                _logger.LogError(
                    "Fisierul main.py nu exista: {Path}",
                    mainPath);

                return;
            }

            CreatePythonJob();

            var startInfo = new ProcessStartInfo
            {
                FileName = pythonPath,

                Arguments =
                    "-X utf8 -m uvicorn main:app " +
                    "--host 127.0.0.1 --port 8000",

                WorkingDirectory = _workingDirectory,

                UseShellExecute = false,

                CreateNoWindow = true,

                RedirectStandardOutput = true,

                RedirectStandardError = true,

                StandardOutputEncoding = Encoding.UTF8,

                StandardErrorEncoding = Encoding.UTF8
            };

            startInfo.Environment["PYTHONUTF8"] = "1";

            startInfo.Environment["PYTHONIOENCODING"] = "utf-8";

            startInfo.Environment["PYTHONUNBUFFERED"] = "1";

            var process = new Process
            {
                StartInfo = startInfo
            };

            process.OutputDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    _logger.LogInformation(
                        "Python AI: {Message}", e.Data);
                }
            };

            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    _logger.LogInformation(
                        "Python AI: {Message}", e.Data);
                }
            };

            try
            {
                if (!process.Start())
                {
                    process.Dispose();

                    StopPythonServer();

                    return;
                }

                _pythonProcess = process;

                bool assigned = AssignProcessToJobObject(
                    _jobHandle,
                    process.Handle);

                if (!assigned)
                {
                    throw new InvalidOperationException(
                        "Procesul Python nu a putut fi asociat " +
                        "cu Job Object. " +
                        $"Cod Windows: {Marshal.GetLastWin32Error()}");
                }

                process.BeginOutputReadLine();

                process.BeginErrorReadLine();

                _logger.LogInformation(
                    "Serverul Python AI a fost pornit automat. " +
                    "PID: {ProcessId}",
                    process.Id);

                _logger.LogInformation(
                    "Protectia pentru oprirea automata " +
                    "a proceselor Python este activa.");
            }
            catch
            {
                if (_pythonProcess == null)
                {
                    process.Dispose();
                }

                StopPythonServer();

                throw;
            }
        }

        private void StopPythonServer()
        {
            try
            {
                if (_pythonProcess != null &&
                    !_pythonProcess.HasExited)
                {
                    _pythonProcess.Kill(
                        entireProcessTree: true);

                    _pythonProcess.WaitForExit(5000);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Serverul Python nu a putut fi oprit normal.");
            }
            finally
            {
                if (_jobHandle != IntPtr.Zero)
                {
                    CloseHandle(_jobHandle);

                    _jobHandle = IntPtr.Zero;
                }

                if (_pythonProcess != null)
                {
                    _pythonProcess.Dispose();

                    _pythonProcess = null;

                    _logger.LogInformation(
                        "Serverul Python AI a fost oprit.");
                }
            }
        }
    }
}
