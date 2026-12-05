using System;
using System.Threading;
using PontoDoGesso.Servicos;
using Xunit;

namespace PontoDoGesso.Testes
{
    public class InstanciaUnicaTestes
    {
        [Fact]
        public void NomeDoMutexEhPorUsuario()
        {
            Assert.Equal(@"Local\PontoDoGesso-S-1-5-21-1", InstanciaUnica.NomeMutex("S-1-5-21-1"));
            Assert.NotEqual(InstanciaUnica.NomeMutex("S-1-5-21-1"), InstanciaUnica.NomeMutex("S-1-5-21-2"));
            Assert.Equal(@"Local\PontoDoGesso-PC_lucca", InstanciaUnica.NomeMutex(@"PC\lucca"));
            Assert.StartsWith(@"Local\PontoDoGesso-", InstanciaUnica.NomeDoUsuarioAtual());
        }

        [Fact]
        public void SegundaTentativaFalhaEnquantoAPrimeiraEstaAberta()
        {
            var nome = InstanciaUnica.NomeMutex("teste-" + Guid.NewGuid().ToString("N"));
            using (var primeira = InstanciaUnica.TentarAdquirir(nome, TimeSpan.Zero))
            {
                Assert.NotNull(primeira);
                // Outra thread faz o papel da segunda execução (o Mutex é reentrante na mesma thread)
                Assert.False(EmOutraThread(nome));
            }

            Assert.True(EmOutraThread(nome));
        }

        private static bool EmOutraThread(string nome)
        {
            var conseguiu = false;
            var thread = new Thread(() =>
            {
                using (var instancia = InstanciaUnica.TentarAdquirir(nome, TimeSpan.Zero))
                    conseguiu = instancia != null;
            });
            thread.Start();
            thread.Join();
            return conseguiu;
        }
    }
}
