using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;

namespace PontoDoGesso.Servicos
{
    /// <summary>
    /// Impede abrir o app duas vezes para o mesmo usuário (Mutex nomeado). A segunda execução traz a janela
    /// já aberta para a frente e se encerra. O Atualizador e o --autoteste não passam por aqui.
    /// </summary>
    public sealed class InstanciaUnica : IDisposable
    {
        private Mutex _mutex;

        private InstanciaUnica(Mutex mutex)
        {
            _mutex = mutex;
        }

        /// <summary>Nome do Mutex: um por usuário do Windows (SID), sem caracteres inválidos.</summary>
        public static string NomeMutex(string usuario)
        {
            var limpo = string.IsNullOrEmpty(usuario) ? "desconhecido" : usuario.Replace('\\', '_').Replace('/', '_');
            return @"Local\PontoDoGesso-" + limpo;
        }

        public static string NomeDoUsuarioAtual()
        {
            using (var identidade = WindowsIdentity.GetCurrent())
                return NomeMutex(identidade.User?.Value ?? identidade.Name);
        }

        /// <summary>Tenta ser a única instância; devolve null se outra já está aberta (depois de esperar <paramref name="espera"/>).</summary>
        public static InstanciaUnica TentarAdquirir(string nome, TimeSpan espera)
        {
            var mutex = new Mutex(false, nome);
            bool adquirido;
            try
            {
                adquirido = mutex.WaitOne(espera, false);
            }
            catch (AbandonedMutexException)
            {
                // A instância anterior caiu sem soltar: agora é nossa
                adquirido = true;
            }

            if (adquirido)
                return new InstanciaUnica(mutex);

            mutex.Dispose();
            return null;
        }

        /// <summary>Procura a janela principal do outro processo do app e traz para a frente (restaura se minimizada).</summary>
        public static bool TrazerOutraParaFrente()
        {
            using (var atual = Process.GetCurrentProcess())
            {
                foreach (var processo in Process.GetProcessesByName(atual.ProcessName))
                {
                    using (processo)
                    {
                        if (processo.Id == atual.Id || processo.SessionId != atual.SessionId)
                            continue;

                        var janela = processo.MainWindowHandle;
                        if (janela == IntPtr.Zero)
                            continue;

                        if (IsIconic(janela))
                            ShowWindow(janela, SwRestore);
                        SetForegroundWindow(janela);
                        return true;
                    }
                }
            }

            return false;
        }

        public void Dispose()
        {
            if (_mutex == null)
                return;

            _mutex.ReleaseMutex();
            _mutex.Dispose();
            _mutex = null;
        }

        private const int SwRestore = 9;

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr janela);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr janela, int comando);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr janela);
    }
}
