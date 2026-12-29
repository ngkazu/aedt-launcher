using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace aedt_launcher
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private const string InstanceName = "aedt-launcher-single-instance";
        private const int ConnectTimeoutMilliseconds = 3000;
        private const int ListenRetryDelayMilliseconds = 1000;

        private Mutex? singleInstanceMutex;
        private bool ownsSingleInstanceMutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            singleInstanceMutex = new Mutex(true, @"Local\" + InstanceName, out bool createdNew);
            ownsSingleInstanceMutex = createdNew;
            if (!createdNew)
            {
                SendToRunningInstance(e.Args);
                Shutdown();
                return;
            }

            var window = new MainWindow();
            MainWindow = window;
            window.Show();
            _ = Task.Run(() => ListenForRequestsAsync(window));
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (ownsSingleInstanceMutex)
            {
                singleInstanceMutex?.ReleaseMutex();
            }
            singleInstanceMutex?.Dispose();
            base.OnExit(e);
        }

        private static void SendToRunningInstance(string[] paths)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", InstanceName, PipeDirection.Out);
                client.Connect(ConnectTimeoutMilliseconds);
                using var writer = new StreamWriter(client, new UTF8Encoding(false));
                writer.Write(string.Join('\n', paths));
                writer.Flush();
            }
            catch (Exception ex) when (ex is IOException or TimeoutException)
            {
                MessageBox.Show("Could not send the files to the running AEDT Launcher.", "AEDT Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static async Task ListenForRequestsAsync(MainWindow window)
        {
            while (true)
            {
                try
                {
                    using var server = new NamedPipeServerStream(InstanceName, PipeDirection.In, NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    await server.WaitForConnectionAsync();
                    using var reader = new StreamReader(server, Encoding.UTF8);
                    string[] paths = (await reader.ReadToEndAsync()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
                    window.Dispatcher.Invoke(() => window.ReceiveFiles(paths));
                }
                catch (IOException)
                {
                    // Wait before retrying so that a persistent pipe error does not cause a busy loop.
                    await Task.Delay(ListenRetryDelayMilliseconds);
                }
            }
        }
    }
}
