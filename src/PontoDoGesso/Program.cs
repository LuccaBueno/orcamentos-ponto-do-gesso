using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using PontoDoGesso.Dados;
using PontoDoGesso.Forms;
using PontoDoGesso.Servicos;

namespace PontoDoGesso
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            // useUserOverride = false: ignora o formato regional personalizado no Windows
            var cultura = new CultureInfo("pt-BR", false);
            CultureInfo.DefaultThreadCurrentCulture = cultura;
            CultureInfo.DefaultThreadCurrentUICulture = cultura;
            Thread.CurrentThread.CurrentCulture = cultura;
            Thread.CurrentThread.CurrentUICulture = cultura;

            // Sem janelas: usado pelo empacotamento para conferir a pasta do app montada (lib\, SQLite, PDF)
            if (args.Length > 0 && args[0] == Autoteste.Argumento)
                return Autoteste.Executar(args.Length > 1 ? args[1] : null);

            // Uma instância só por usuário: a segunda traz a janela aberta para a frente e sai
            var nome = InstanciaUnica.NomeDoUsuarioAtual();
            var instancia = InstanciaUnica.TentarAdquirir(nome, TimeSpan.Zero);
            if (instancia == null)
            {
                if (InstanciaUnica.TrazerOutraParaFrente())
                    return 0;

                // Sem janela: a outra está fechando (ex.: atualização); espera um pouco antes de desistir
                instancia = InstanciaUnica.TentarAdquirir(nome, TimeSpan.FromSeconds(10));
                if (instancia == null)
                {
                    InstanciaUnica.TrazerOutraParaFrente();
                    return 0;
                }
            }

            using (instancia)
                return Abrir();
        }

        private static int Abrir()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => TratarErro(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => TratarErro(e.ExceptionObject as Exception);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Caminhos.CriarPastas();
            PrepararBanco();
            Application.Run(new FormPrincipal { VerificarAtualizacaoAoAbrir = true });
            return 0;
        }

        private static void PrepararBanco()
        {
            try
            {
                var banco = new Banco();
                banco.Preparar();
                new Backup(banco).AutomaticoSeNecessario(DateTime.Now);

                // Rodando pelo Visual Studio, não cria atalhos apontando para a pasta bin
                if (!System.Diagnostics.Debugger.IsAttached)
                    AtalhosWindows.AoAbrir(banco);
            }
            catch (Exception erro)
            {
                // O app abre mesmo assim: o Diagnóstico precisa continuar disponível para investigar
                TratarErro(erro);
            }
        }

        private static void TratarErro(Exception erro)
        {
            Log.RegistrarErro(erro);
            MessageBox.Show(
                "Aconteceu um erro inesperado. Se o problema continuar, envie o arquivo de log:\n\n" + Log.ArquivoDoMes(Caminhos.PastaLogs),
                "Ponto do Gesso", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
