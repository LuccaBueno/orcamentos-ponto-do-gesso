using System;
using System.IO;
using System.Reflection;
using PontoDoGesso.Dados;

namespace PontoDoGesso.Servicos
{
    /// <summary>
    /// Atalhos "Ponto do Gesso" no Menu Iniciar e na Área de Trabalho, criados ao abrir o app.
    /// O do Menu Iniciar é recriado sempre que faltar; o da Área de Trabalho só na primeira execução
    /// (se o usuário apagar, não volta).
    /// </summary>
    public static class AtalhosWindows
    {
        public const string NomeArquivo = "Ponto do Gesso.lnk";
        public const string ChaveAreaTrabalho = "atalho.area_trabalho_criado";

        public class Decisao
        {
            public bool CriarMenuIniciar { get; set; }
            public bool CriarAreaTrabalho { get; set; }
            /// <summary>Grava nas configurações que a Área de Trabalho já foi tratada.</summary>
            public bool MarcarAreaTrabalho { get; set; }
        }

        public static Decisao Decidir(bool existeMenuIniciar, bool existeAreaTrabalho, bool areaTrabalhoJaTratada) =>
            new Decisao
            {
                CriarMenuIniciar = !existeMenuIniciar,
                CriarAreaTrabalho = !areaTrabalhoJaTratada && !existeAreaTrabalho,
                MarcarAreaTrabalho = !areaTrabalhoJaTratada
            };

        /// <summary>Decide, chama as ações de criação e grava a marca da Área de Trabalho.</summary>
        public static Decisao Aplicar(ConfiguracaoRepositorio configuracoes, bool existeMenuIniciar, bool existeAreaTrabalho, Action criarMenuIniciar, Action criarAreaTrabalho)
        {
            var decisao = Decidir(existeMenuIniciar, existeAreaTrabalho, configuracoes.Obter(ChaveAreaTrabalho) == "1");

            if (decisao.CriarMenuIniciar)
                criarMenuIniciar();
            if (decisao.CriarAreaTrabalho)
                criarAreaTrabalho();
            if (decisao.MarcarAreaTrabalho)
                configuracoes.Definir(ChaveAreaTrabalho, "1");

            return decisao;
        }

        /// <summary>Chamado ao abrir o app. Nunca impede a abertura: um erro só vai para o log.</summary>
        public static void AoAbrir(Banco banco)
        {
            try
            {
                var exe = Assembly.GetEntryAssembly().Location;
                var menu = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                var area = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

                // O instalador pode ter criado os atalhos na pasta de todos os usuários
                var existeMenu = Existe(menu) || Existe(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms));
                var existeArea = Existe(area) || Existe(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));

                Aplicar(new ConfiguracaoRepositorio(banco), existeMenu, existeArea,
                    () => Criar(Path.Combine(menu, NomeArquivo), exe),
                    () => Criar(Path.Combine(area, NomeArquivo), exe));
            }
            catch (Exception erro)
            {
                Log.RegistrarErro(erro);
            }
        }

        private static bool Existe(string pasta) => !string.IsNullOrEmpty(pasta) && File.Exists(Path.Combine(pasta, NomeArquivo));

        /// <summary>Usa o WScript.Shell, presente no Windows 7.</summary>
        private static void Criar(string caminho, string exe)
        {
            var tipo = Type.GetTypeFromProgID("WScript.Shell");
            var shell = Activator.CreateInstance(tipo);
            var atalho = tipo.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { caminho });
            var tipoAtalho = atalho.GetType();
            tipoAtalho.InvokeMember("TargetPath", BindingFlags.SetProperty, null, atalho, new object[] { exe });
            tipoAtalho.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, atalho, new object[] { Path.GetDirectoryName(exe) });
            tipoAtalho.InvokeMember("IconLocation", BindingFlags.SetProperty, null, atalho, new object[] { exe + ",0" });
            tipoAtalho.InvokeMember("Description", BindingFlags.SetProperty, null, atalho, new object[] { "Orçamentos da loja Ponto do Gesso" });
            tipoAtalho.InvokeMember("Save", BindingFlags.InvokeMethod, null, atalho, null);
        }
    }
}
