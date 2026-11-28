using System;
using PontoDoGesso.Dados;
using PontoDoGesso.Servicos;
using Xunit;

namespace PontoDoGesso.Testes
{
    /// <summary>Só a decisão de criar ou não os atalhos: as ações de criação são falsas e nada toca nos atalhos reais.</summary>
    public class AtalhosWindowsTestes : IDisposable
    {
        private readonly BancoTemporario _temporario = new BancoTemporario();
        private readonly ConfiguracaoRepositorio _configuracoes;
        private int _menu;
        private int _area;

        public AtalhosWindowsTestes()
        {
            _temporario.Banco.Preparar();
            _configuracoes = new ConfiguracaoRepositorio(_temporario.Banco);
        }

        public void Dispose() => _temporario.Dispose();

        private void Abrir(bool existeMenu, bool existeArea) =>
            AtalhosWindows.Aplicar(_configuracoes, existeMenu, existeArea, () => _menu++, () => _area++);

        [Fact]
        public void PrimeiraExecucaoSemAtalhosCriaOsDoisEMarca()
        {
            Abrir(false, false);

            Assert.Equal(1, _menu);
            Assert.Equal(1, _area);
            Assert.Equal("1", _configuracoes.Obter(AtalhosWindows.ChaveAreaTrabalho));
        }

        [Fact]
        public void ComAtalhosDoInstaladorNaoCriaNadaMasMarca()
        {
            Abrir(true, true);

            Assert.Equal(0, _menu);
            Assert.Equal(0, _area);
            Assert.Equal("1", _configuracoes.Obter(AtalhosWindows.ChaveAreaTrabalho));
        }

        [Fact]
        public void AreaDeTrabalhoApagadaNaoVoltaMasMenuIniciarVolta()
        {
            Abrir(false, false);
            Abrir(false, false);

            Assert.Equal(2, _menu);
            Assert.Equal(1, _area);
        }

        [Fact]
        public void DecidirNaoCriaQuandoJaExiste()
        {
            var decisao = AtalhosWindows.Decidir(true, false, true);

            Assert.False(decisao.CriarMenuIniciar);
            Assert.False(decisao.CriarAreaTrabalho);
            Assert.False(decisao.MarcarAreaTrabalho);
        }
    }
}
