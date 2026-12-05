using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PontoDoGesso.Controles;
using PontoDoGesso.Dados;
using PontoDoGesso.Dominio;
using PontoDoGesso.Servicos;

namespace PontoDoGesso.Forms
{
    public class TelaOrcamento : TelaBase
    {
        public const int LimiteObservacoes = 300;

        private readonly Banco _banco;
        private readonly ClienteRepositorio _clientes;
        private readonly ProdutoRepositorio _produtos;
        private readonly OrcamentoRepositorio _orcamentos;
        private readonly ConfiguracaoRepositorio _configuracoes;

        private Orcamento _orcamento;
        private long? _clienteId;
        private bool _carregando;

        // Entrega preenchida pelo app (cadastro ou endereço anterior) e não editada depois: pode ser limpa ao trocar de cliente
        private bool _entregaDoApp;
        private bool _preenchendoEntrega;
        private bool _alterado;
        private bool _perguntouCadastro;
        private bool _dataManual;
        private bool _ajustandoData;
        private readonly string _cidadePadrao;

        private readonly Label _titulo = new Label { Name = "titulo", AutoSize = true, Font = new Font("Segoe UI", 14F, FontStyle.Bold), Anchor = AnchorStyles.Left };
        private readonly DateTimePicker _data = new DateTimePicker { Name = "data", Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Width = 110, Anchor = AnchorStyles.Right };
        private readonly Label _avisoData = new Label
        {
            Name = "avisoData",
            Text = "data alterada manualmente",
            AutoSize = true,
            Visible = false,
            BackColor = Color.FromArgb(0xFF, 0xF3, 0xB0),
            ForeColor = Color.FromArgb(0x5C, 0x45, 0x00),
            Padding = new Padding(4, 1, 4, 1),
            Anchor = AnchorStyles.Right
        };

        private readonly RadioButton _cadastrado = new RadioButton { Name = "cadastrado", Text = "Cadastrado", AutoSize = true, Checked = true };
        private readonly RadioButton _avulso = new RadioButton { Name = "avulso", Text = "Avulso", AutoSize = true };
        private readonly TextBox _buscaCliente = new TextBox { Name = "buscaCliente", Dock = DockStyle.Fill };
        private readonly Button _novoCliente;
        private readonly TextBox _nome = new TextBox { Name = "nome", Dock = DockStyle.Fill, MaxLength = 120 };
        private readonly CampoTelefone _telefone = new CampoTelefone { Name = "telefone", Anchor = AnchorStyles.Left };
        private readonly Label _avisoCliente = new Label
        {
            Name = "avisoCliente",
            AutoSize = true,
            Visible = false,
            BackColor = Color.FromArgb(0xFF, 0xF3, 0xB0),
            ForeColor = Color.FromArgb(0x5C, 0x45, 0x00),
            Padding = new Padding(6, 3, 6, 3),
            Margin = new Padding(3, 4, 3, 2)
        };

        private readonly RadioButton _entrega = new RadioButton { Name = "entrega", Text = "Entrega", AutoSize = true, Checked = true };
        private readonly RadioButton _retirada = new RadioButton { Name = "retirada", Text = "Retirada na loja", AutoSize = true };
        private readonly TableLayoutPanel _painelEntrega;
        private readonly TextBox _endereco = new TextBox { Name = "endereco", Dock = DockStyle.Fill };
        private readonly TextBox _numero = new TextBox { Name = "numero", Width = 70 };
        private readonly TextBox _bairro = new TextBox { Name = "bairro", Dock = DockStyle.Fill };
        private readonly TextBox _cidade = new TextBox { Name = "cidade", Dock = DockStyle.Fill };
        private readonly TextBox _referencia = new TextBox { Name = "referencia", Dock = DockStyle.Fill };
        private readonly TextBox _receberCom = new TextBox { Name = "receberCom", Dock = DockStyle.Fill, MaxLength = 120 };
        private readonly CampoTelefone _telefoneLocal = new CampoTelefone { Name = "telefoneLocal", Anchor = AnchorStyles.Left };
        private readonly Button _usarCadastro = Estilo.CriarBotao("Usar endereço do cadastro", null);
        private readonly Button _enderecosUsados = Estilo.CriarBotao("Endereços usados antes ▾", null);
        private readonly ContextMenuStrip _menuEnderecos = new ContextMenuStrip { Name = "menuEnderecos" };

        private readonly GradeItens _grade;

        private readonly TextBox _observacoes = new TextBox { Name = "observacoes", Dock = DockStyle.Fill, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, MaxLength = LimiteObservacoes, Height = 46 };
        private readonly Label _contador = new Label { Name = "contador", AutoSize = true, ForeColor = Color.DimGray, Anchor = AnchorStyles.Right };
        private readonly CheckBox _validade = new CheckBox { Name = "validade", Text = "Validade", AutoSize = true };
        private readonly NumericUpDown _validadeDias = new NumericUpDown { Name = "validadeDias", Minimum = 1, Maximum = 365, Width = 55, Enabled = false };
        private readonly Label _validadeAte = new Label { Name = "validadeAte", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(3, 6, 3, 0) };
        private readonly CheckBox _mostrarCnpj = new CheckBox { Name = "mostrarCnpj", Text = "Mostrar CNPJ da empresa neste orçamento", AutoSize = true };
        private readonly Label _dicaCnpj = new Label { Name = "dicaCnpj", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(3, 4, 3, 0) };

        /// <summary>CNPJ da tela Empresa (só dígitos), lido ao abrir a tela; vazio = não cadastrado.</summary>
        private string _cnpjEmpresa;

        private readonly Label _subtotal = new Label { Name = "subtotal", AutoSize = true, Anchor = AnchorStyles.Right };
        private readonly CheckBox _desconto = new CheckBox { Name = "desconto", Text = "Desconto", AutoSize = true };
        private readonly TextBox _descontoValor = new TextBox { Name = "descontoValor", Width = 70, TextAlign = HorizontalAlignment.Right, Enabled = false };
        private readonly RadioButton _descontoReais = new RadioButton { Name = "descontoReais", Text = "R$", AutoSize = true, Checked = true, Enabled = false };
        private readonly RadioButton _descontoPercentual = new RadioButton { Name = "descontoPercentual", Text = "%", AutoSize = true, Enabled = false };
        private readonly Label _descontoCalculado = new Label { Name = "descontoCalculado", AutoSize = true, Anchor = AnchorStyles.Right };
        private readonly CampoMoeda _frete = new CampoMoeda { Name = "frete", Width = 90 };
        private readonly Label _freteExibido = new Label { Name = "freteExibido", AutoSize = true, Anchor = AnchorStyles.Right };
        private readonly Label _total = new Label { Name = "total", AutoSize = true, Anchor = AnchorStyles.Right, Font = new Font("Segoe UI", 12F, FontStyle.Bold) };
        private readonly Label _erroTotais = new Label { Name = "erroTotais", AutoSize = true, MaximumSize = new Size(360, 0), ForeColor = Color.Firebrick, Anchor = AnchorStyles.Right };

        // Observação do cadastro do cliente: na faixa amarela (só no app) e na caixa que a inclui no orçamento (desmarcada por padrão)
        private readonly FlowLayoutPanel _faixaAviso = new FlowLayoutPanel { Name = "faixaAviso", AutoSize = true, WrapContents = false, Visible = false, Margin = new Padding(0) };
        private readonly CheckBox _incluirObsCliente = new CheckBox { Name = "incluirObsCliente", AutoSize = true, Visible = false, UseMnemonic = false };
        /// <summary>Texto que a caixa inclui: a cópia guardada no orçamento ou, se ainda não tem, a observação do cadastro; nulo = sem observação.</summary>
        private string _observacaoCadastro;

        // Controle de saídas (só no app, nunca sai no orçamento)
        private readonly CheckBox _controlarSaidas = new CheckBox { Name = "controlarSaidas", Text = "Controlar saídas", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 0, 3, 0) };
        private readonly Button _saiuTudo = Estilo.CriarBotao("Saiu tudo", null);
        private readonly Label _resumoSaidas = new Label { Name = "resumoSaidas", AutoSize = true, Visible = false, Margin = new Padding(3, 6, 3, 0), Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        private bool _ajustandoSaida;

        // Versões: o orçamento abre na atual; uma antiga abre nesta mesma tela, só para ver e exportar de novo
        private readonly Label _rotuloVersao = new Label { Name = "rotuloVersao", Text = "Versão:", AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = Color.DimGray, Margin = new Padding(12, 0, 0, 0), Visible = false };
        private readonly ComboBox _seletorVersao = new ComboBox { Name = "seletorVersao", DropDownStyle = ComboBoxStyle.DropDownList, Width = 120, Anchor = AnchorStyles.Left, Visible = false };
        private readonly TableLayoutPanel _faixaVersaoAntiga = new TableLayoutPanel { Name = "faixaVersaoAntiga", Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Visible = false, BackColor = Color.FromArgb(0xFF, 0xF3, 0xB0), Margin = new Padding(0, 0, 0, 4), Padding = new Padding(4, 2, 4, 2) };
        private readonly Label _textoVersaoAntiga = new Label { Name = "textoVersaoAntiga", AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = Color.FromArgb(0x5C, 0x45, 0x00), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
        private readonly List<Orcamento> _versoes = new List<Orcamento>();
        private readonly List<Control> _editaveis = new List<Control>();
        /// <summary>A versão atual do orçamento aberto (a que se edita); com uma antiga na tela, continua apontando para a atual.</summary>
        private Orcamento _atual;
        private bool _somenteLeitura;
        private bool _mudandoVersao;
        private Button _salvar;
        private FlowLayoutPanel _painelFrete;

        private readonly ToolTip _dicas = new ToolTip();
        private readonly AcoesExportacao _acoes;
        private Button _whatsapp;

        private readonly List<Control> _suspensos = new List<Control>();
        private readonly ListaSugestoes _sugestoesClientes;
        private readonly BarraItem _barra = new BarraItem { Name = "barraItem", Dock = DockStyle.Fill };

        public TelaOrcamento(Banco banco, Orcamento orcamento = null, Cliente cliente = null)
        {
            _banco = banco;
            _clientes = new ClienteRepositorio(banco);
            _produtos = new ProdutoRepositorio(banco);
            _orcamentos = new OrcamentoRepositorio(banco);
            _configuracoes = new ConfiguracaoRepositorio(banco);
            _acoes = CriarAcoes(banco);

            // O layout fica parado durante a montagem (ver Suspenso)
            SuspendLayout();
            _telefone.DddPadrao = _configuracoes.Obter("cliente.ddd_padrao") ?? "12";
            _telefoneLocal.DddPadrao = _telefone.DddPadrao;
            _cidadePadrao = _configuracoes.Obter("cliente.cidade_padrao") ?? new Cliente().Cidade;
            _validadeDias.Value = LerValidadeSugerida();
            _cnpjEmpresa = Formatacao.SomenteDigitos(_configuracoes.Obter("loja.cnpj"));
            _mostrarCnpj.CheckedChanged += (s, e) => AtualizarCnpj();

            _novoCliente = Estilo.CriarBotao("+ Novo", (s, e) => CadastrarCliente());
            _novoCliente.Name = "novoCliente";
            _dicas.SetToolTip(_novoCliente, "Cadastra um cliente novo e já o escolhe para este orçamento.");

            _painelEntrega = CriarPainelEntrega();
            _grade = CriarGrade();

            var layout = Suspenso(new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(8, 6, 8, 0) });
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            AdicionarLinha(layout, CriarFaixaVersaoAntiga(), SizeType.AutoSize);
            AdicionarLinha(layout, CriarCabecalho(), SizeType.AutoSize);
            AdicionarLinha(layout, Editavel(CriarCliente()), SizeType.AutoSize);
            AdicionarLinha(layout, Editavel(CriarEntrega()), SizeType.AutoSize);
            AdicionarLinha(layout, CriarItens(), SizeType.AutoSize);
            AdicionarLinha(layout, _grade, SizeType.Percent);
            AdicionarLinha(layout, CriarLinhaSaidas(new Label
            {
                Name = "dicaItens",
                Text = "Na lista: − e + (botões ou teclas) mudam a quantidade · lixeira ou Delete remove · arrastar ou Ctrl+↑/↓ muda a ordem · F2 corrige a célula",
                AutoSize = false,
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                Height = 17,
                Font = new Font("Segoe UI", 8.25F),
                ForeColor = Color.DimGray,
                Anchor = AnchorStyles.Left | AnchorStyles.Right
            }), SizeType.AutoSize);
            AdicionarLinha(layout, Editavel(CriarRodape()), SizeType.AutoSize);

            Controls.Add(layout);
            Controls.Add(CriarBotoes());

            _sugestoesClientes = new ListaSugestoes(this, texto => _clientes.Buscar(texto).Take(10), DescreverCliente);
            _sugestoesClientes.Ligar(_buscaCliente);
            _sugestoesClientes.Escolhido += (s, e) =>
            {
                // Cliente escolhido pelo teclado: o próximo passo é lançar os itens
                SelecionarCliente((Cliente)e.Valor);
                _barra.CampoProduto.Focus();
            };

            _barra.LigarSugestoes(this, texto => _produtos.Buscar(texto).Take(10), DescreverProduto);
            _barra.Adicionado += (s, e) => AdicionarItem(e.Item, e.Produto);

            LigarAlteracoes();

            if (orcamento != null)
                Exibir(orcamento);
            else
                Exibir(new Orcamento { Data = Hoje });

            if (cliente != null)
            {
                SelecionarCliente(cliente);
                _alterado = false;
            }

            for (var i = _suspensos.Count - 1; i >= 0; i--)
                _suspensos[i].ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();

            // A data vem primeiro no Tab, mas quase nunca muda: a janela abre com o cursor no cliente
            ControleInicial = _buscaCliente.Enabled ? (Control)_buscaCliente : _nome;
        }

        public Orcamento Orcamento => _orcamento;

        /// <summary>Há algo não salvo (inclusive um item digitado na barra e ainda não adicionado). Versão antiga na tela nunca tem.</summary>
        public bool Alterado => !_somenteLeitura && (_alterado || !_barra.Vazia);

        /// <summary>Uma versão antiga está na tela, só para ver e exportar de novo.</summary>
        public bool SomenteLeitura => _somenteLeitura;

        /// <summary>Controles que ficam desabilitados com uma versão antiga na tela.</summary>
        private T Editavel<T>(T controle) where T : Control
        {
            _editaveis.Add(controle);
            return controle;
        }

        /// <summary>A data foi mudada à mão nesta tela: o app não a troca mais sozinho.</summary>
        public bool DataAlteradaAMao => _dataManual;

        /// <summary>Dia de hoje no relógio do Windows (lido a cada vez, nunca guardado).</summary>
        protected virtual DateTime Hoje => DateTime.Today;

        public string DicaDe(Control controle) => _dicas.GetToolTip(controle);

        private static void AdicionarLinha(TableLayoutPanel layout, Control controle, SizeType tamanho)
        {
            layout.RowStyles.Add(tamanho == SizeType.Percent ? new RowStyle(SizeType.Percent, 100F) : new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(controle, 0, layout.RowCount);
            layout.RowCount++;
        }

        /// <summary>Painel com o layout parado até o fim da montagem; sem isso cada controle acrescentado remede os painéis AutoSize e a tela demora para abrir.</summary>
        private T Suspenso<T>(T painel) where T : Control
        {
            painel.SuspendLayout();
            _suspensos.Add(painel);
            return painel;
        }

        /// <summary>
        /// Título do bloco (Cliente, Entrega, Itens) na mesma linha dos primeiros campos: sobra altura para a lista de itens
        /// em monitor 1024×768. (O GroupBox com AutoSize cortava linhas ao mostrar/esconder o aviso do cliente.)
        /// </summary>
        private Label Titulo(string texto) =>
            new Label { Text = texto, AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font(Font, FontStyle.Bold), ForeColor = Color.FromArgb(0xC5, 0x5A, 0x11), Margin = new Padding(0, 0, 8, 0), MinimumSize = new Size(58, 0) };

        private static Label Rotulo(string texto) => new Label { Text = texto, AutoSize = true, Anchor = AnchorStyles.Left };

        private int LerValidadeSugerida() =>
            int.TryParse(_configuracoes.Obter("orcamento.validade_sugerida_dias"), out var dias) && dias >= 1 && dias <= 365 ? dias : 7;

        // ---------- montagem da tela ----------

        private Control CriarCabecalho()
        {
            var cabecalho = Suspenso(new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4 });
            cabecalho.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            cabecalho.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cabecalho.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cabecalho.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var titulo = Suspenso(new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), Anchor = AnchorStyles.Left });
            titulo.Controls.Add(_titulo);
            titulo.Controls.Add(_rotuloVersao);
            titulo.Controls.Add(_seletorVersao);
            cabecalho.Controls.Add(titulo, 0, 0);
            cabecalho.Controls.Add(_avisoData, 1, 0);
            cabecalho.Controls.Add(Rotulo("Data"), 2, 0);
            cabecalho.Controls.Add(Editavel(_data), 3, 0);
            _dicas.SetToolTip(_avisoData, "A data foi escolhida à mão: o app não troca mais pela data de hoje.");
            _dicas.SetToolTip(_seletorVersao, "Versões já enviadas deste orçamento. Uma versão antiga abre só para ver e exportar de novo.");
            _seletorVersao.SelectedIndexChanged += (s, e) => AoEscolherVersao();
            return cabecalho;
        }

        /// <summary>Faixa do topo com uma versão antiga na tela, com o botão que volta para a atual.</summary>
        private Control CriarFaixaVersaoAntiga()
        {
            Suspenso(_faixaVersaoAntiga);
            _faixaVersaoAntiga.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _faixaVersaoAntiga.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var voltar = Estilo.CriarBotao("Voltar para a atual", (s, e) => VoltarParaAtual());
            voltar.Name = "voltarAtual";
            voltar.BackColor = SystemColors.Control;
            _faixaVersaoAntiga.Controls.Add(_textoVersaoAntiga, 0, 0);
            _faixaVersaoAntiga.Controls.Add(voltar, 1, 0);
            return _faixaVersaoAntiga;
        }

        private Control CriarCliente()
        {
            var tabela = Suspenso(new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4, Margin = new Padding(0, 2, 0, 2) });
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var tipos = Suspenso(new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) });
            tipos.Controls.Add(Titulo("Cliente"));
            tipos.Controls.Add(_cadastrado);
            tipos.Controls.Add(_avulso);
            tabela.Controls.Add(tipos, 0, 0);

            var busca = Suspenso(new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, Margin = new Padding(0) });
            busca.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            busca.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            busca.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            busca.Controls.Add(Rotulo("Buscar (código, nome ou telefone):"), 0, 0);
            busca.Controls.Add(_buscaCliente, 1, 0);
            busca.Controls.Add(_novoCliente, 2, 0);
            tabela.Controls.Add(busca, 1, 0);
            tabela.SetColumnSpan(busca, 3);

            // Nome e telefone numa linha própria: o nome começa logo depois do rótulo, sem o vão da coluna dos botões de tipo
            var nome = Suspenso(new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4, Margin = new Padding(0) });
            nome.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            nome.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            nome.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            nome.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            nome.Controls.Add(new Label { Text = "Nome *", AutoSize = true, Anchor = AnchorStyles.Left, MinimumSize = new Size(66, 0) }, 0, 0);
            nome.Controls.Add(_nome, 1, 0);
            nome.Controls.Add(Rotulo("Telefone"), 2, 0);
            nome.Controls.Add(_telefone, 3, 0);
            tabela.Controls.Add(nome, 0, 1);
            tabela.SetColumnSpan(nome, 4);

            _faixaAviso.Controls.Add(_avisoCliente);
            tabela.Controls.Add(_faixaAviso, 0, 2);
            tabela.SetColumnSpan(_faixaAviso, 4);

            _cadastrado.CheckedChanged += (s, e) => AoMudarTipoCliente();
            return tabela;
        }

        private Control CriarEntrega()
        {
            var tabela = Suspenso(new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, Margin = new Padding(0, 2, 0, 2) });
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            var tipos = Suspenso(new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) });
            tipos.Controls.Add(Titulo("Entrega"));
            tipos.Controls.Add(_entrega);
            tipos.Controls.Add(_retirada);

            // Ajudas para preencher a entrega (somem junto com os campos na retirada)
            _usarCadastro.Name = "usarCadastro";
            _usarCadastro.Margin = new Padding(16, 0, 3, 0);
            _usarCadastro.Click += (s, e) => UsarEnderecoDoCadastro();
            _enderecosUsados.Name = "enderecosUsados";
            _enderecosUsados.Margin = new Padding(3, 0, 3, 0);
            _enderecosUsados.Click += (s, e) => MostrarEnderecosUsados();
            _dicas.SetToolTip(_usarCadastro, "Preenche a entrega com o endereço do cadastro do cliente (dá para editar depois).");
            _dicas.SetToolTip(_enderecosUsados, "Mostra os endereços de entrega dos orçamentos anteriores deste cliente para escolher um.");
            tipos.Controls.Add(_usarCadastro);
            tipos.Controls.Add(_enderecosUsados);
            tabela.Controls.Add(tipos, 0, 0);
            tabela.Controls.Add(_painelEntrega, 0, 1);

            _retirada.CheckedChanged += (s, e) => AoMudarTipoEntrega();
            return tabela;
        }

        private TableLayoutPanel CriarPainelEntrega()
        {
            var painel = Suspenso(new TableLayoutPanel { Name = "painelEntrega", Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 6, Margin = new Padding(0) });
            painel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            painel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            painel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            painel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            painel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            painel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));

            painel.Controls.Add(Rotulo("Endereço"), 0, 0);
            painel.Controls.Add(_endereco, 1, 0);
            painel.Controls.Add(Rotulo("Nº"), 2, 0);
            painel.Controls.Add(_numero, 3, 0);
            painel.Controls.Add(Rotulo("Bairro"), 4, 0);
            painel.Controls.Add(_bairro, 5, 0);

            painel.Controls.Add(Rotulo("Cidade"), 0, 1);
            painel.Controls.Add(_cidade, 1, 1);
            painel.Controls.Add(Rotulo("Ponto de referência"), 2, 1);
            painel.SetColumnSpan(painel.GetControlFromPosition(2, 1), 3);
            painel.Controls.Add(_referencia, 5, 1);

            painel.Controls.Add(Rotulo("Receber com"), 0, 2);
            painel.Controls.Add(_receberCom, 1, 2);
            painel.Controls.Add(Rotulo("Telefone no local"), 2, 2);
            painel.SetColumnSpan(painel.GetControlFromPosition(2, 2), 3);
            painel.Controls.Add(_telefoneLocal, 5, 2);

            return painel;
        }

        private GradeItens CriarGrade()
        {
            var grade = new GradeItens
            {
                Name = "itens",
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AllowUserToOrderColumns = false,
                MultiSelect = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                MinimumSize = new Size(0, 120),
                RowTemplate = { Height = 26 }
            };

            grade.Columns.Add(Estilo.CriarColuna("codigo", "Cód.", 7));
            grade.Columns.Add(BotaoDaLinha(GradeItens.ColunaMenos, "−", "Diminuir a quantidade (tecla −)"));
            grade.Columns.Add(Estilo.CriarColuna("quantidade", "Qtd", 8));
            grade.Columns.Add(BotaoDaLinha(GradeItens.ColunaMais, "+", "Aumentar a quantidade (tecla +)"));
            grade.Columns.Add(Estilo.CriarColuna("unidade", "Un", 7));
            grade.Columns.Add(Estilo.CriarColuna("descricao", "Descrição", 48));
            grade.Columns.Add(Estilo.CriarColuna("unitario", "Unitário", 13));
            grade.Columns.Add(Estilo.CriarColuna("total", "Total", 13));
            var lixeira = Icones.Desenhar(Icones.Lixeira, 18, Color.Firebrick);
            grade.Columns.Add(new DataGridViewImageColumn
            {
                Name = GradeItens.ColunaRemover,
                HeaderText = "",
                ToolTipText = "Remover o item (Delete)",
                Image = lixeira,
                DefaultCellStyle = { NullValue = lixeira },
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 32,
                Resizable = DataGridViewTriState.False
            });

            // Controle de saídas: colunas escondidas até marcar "Controlar saídas"
            grade.Columns.Add(BotaoDaLinha(GradeItens.ColunaSaiuMenos, "−", "Diminuir o que saiu/foi entregue"));
            grade.Columns.Add(Estilo.CriarColuna(GradeItens.ColunaSaiu, "Saiu/Entregue", 10));
            grade.Columns.Add(BotaoDaLinha(GradeItens.ColunaSaiuMais, "+", "Aumentar o que saiu/foi entregue (até a quantidade do item)"));
            grade.Columns.Add(Estilo.CriarColuna("falta", "Falta", 8));
            var saiuTudo = BotaoDaLinha(GradeItens.ColunaSaiuTudo, "Saiu tudo", "Marca que toda a quantidade deste item já saiu ou foi entregue");
            saiuTudo.Width = 70;
            saiuTudo.DefaultCellStyle.Font = new Font("Segoe UI", 8.25F);
            grade.Columns.Add(saiuTudo);
            foreach (var nome in new[] { GradeItens.ColunaSaiuMenos, GradeItens.ColunaSaiu, GradeItens.ColunaSaiuMais, "falta", GradeItens.ColunaSaiuTudo })
                grade.Columns[nome].Visible = false;
            grade.Columns["falta"].ReadOnly = true;
            grade.Columns["falta"].DefaultCellStyle.BackColor = Color.FromArgb(0xF4, 0xF4, 0xF4);
            grade.Columns["falta"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grade.Columns[GradeItens.ColunaSaiu].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            grade.Columns["codigo"].ReadOnly = true;
            grade.Columns["total"].ReadOnly = true;
            grade.Columns["codigo"].DefaultCellStyle.ForeColor = Color.DimGray;
            grade.Columns["codigo"].DefaultCellStyle.BackColor = Color.FromArgb(0xF4, 0xF4, 0xF4);
            grade.Columns["total"].DefaultCellStyle.BackColor = Color.FromArgb(0xF4, 0xF4, 0xF4);
            grade.Columns["quantidade"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grade.Columns["unitario"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grade.Columns["total"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            ((DataGridViewTextBoxColumn)grade.Columns["descricao"]).MaxInputLength = 200;

            grade.CellEndEdit += AoTerminarEdicao;
            grade.CellValueChanged += (s, e) =>
            {
                var coluna = grade.Columns[e.ColumnIndex].Name;
                if (e.RowIndex < 0 || coluna == "total" || coluna == "codigo" || coluna == "falta")
                    return;

                if (coluna == GradeItens.ColunaSaiu)
                    AoMudarSaida(grade.Rows[e.RowIndex]);
                else
                    Recalcular();
            };
            grade.RowsRemoved += (s, e) => Recalcular();
            // Mudar a ordem tira a linha e põe de volta: sem recalcular, o subtotal ficava sem ela (o RowsRemoved recalcula sem a linha)
            grade.OrdemMudou += (s, e) =>
            {
                Recalcular();
                MarcarAlterado();
            };
            return grade;
        }

        private Control CriarRodape()
        {
            var rodape = Suspenso(new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 4, 0, 0) });
            rodape.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            // Totais numa coluna de largura fixa (12 de margem + 252 + 112): ver o comentário dos totais
            rodape.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 376F));

            // Esquerda: observações e validade
            var esquerda = Suspenso(new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = new Padding(0) });
            esquerda.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            esquerda.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            esquerda.Controls.Add(Rotulo("Observações (saem no orçamento)"), 0, 0);
            esquerda.Controls.Add(_contador, 1, 0);
            esquerda.Controls.Add(_observacoes, 0, 1);
            esquerda.SetColumnSpan(_observacoes, 2);

            var validade = Suspenso(new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 4, 0, 0) });
            validade.Controls.Add(_validade);
            validade.Controls.Add(_validadeDias);
            validade.Controls.Add(new Label { Text = "dias", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            validade.Controls.Add(_validadeAte);
            esquerda.Controls.Add(validade, 0, 2);
            esquerda.SetColumnSpan(validade, 2);

            var cnpj = Suspenso(new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) });
            cnpj.Controls.Add(_mostrarCnpj);
            cnpj.Controls.Add(_dicaCnpj);
            esquerda.Controls.Add(cnpj, 0, 3);
            esquerda.SetColumnSpan(cnpj, 2);

            esquerda.Controls.Add(_incluirObsCliente, 0, 4);
            esquerda.SetColumnSpan(_incluirObsCliente, 2);

            // Direita: totais, sem tamanho automático, ocupando a coluna fixa do rodapé e com colunas de largura fixa. Com AutoSize
            // (painel automático dentro de painel automático), às vezes o layout dos totais ficava velho e o valor saía da borda
            var totais = Suspenso(new TableLayoutPanel { ColumnCount = 2, Margin = new Padding(12, 0, 0, 0), Dock = DockStyle.Fill, MinimumSize = new Size(0, 132) });
            totais.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 252F));
            totais.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112F));

            totais.Controls.Add(Rotulo("Subtotal"), 0, 0);
            totais.Controls.Add(_subtotal, 1, 0);

            var tiposDesconto = Suspenso(new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) });
            tiposDesconto.Controls.Add(_descontoReais);
            tiposDesconto.Controls.Add(_descontoPercentual);
            var desconto = Suspenso(new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) });
            desconto.Controls.Add(_desconto);
            desconto.Controls.Add(_descontoValor);
            desconto.Controls.Add(tiposDesconto);
            totais.Controls.Add(desconto, 0, 1);
            totais.Controls.Add(_descontoCalculado, 1, 1);

            var frete = _painelFrete = Suspenso(new FlowLayoutPanel { Name = "painelFrete", AutoSize = true, WrapContents = false, Margin = new Padding(0) });
            frete.Controls.Add(new Label { Text = "Frete (R$)", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            frete.Controls.Add(_frete);
            totais.Controls.Add(frete, 0, 2);
            totais.Controls.Add(_freteExibido, 1, 2);

            totais.Controls.Add(new Label { Text = "TOTAL", AutoSize = true, Anchor = AnchorStyles.Left, Font = _total.Font }, 0, 3);
            totais.Controls.Add(_total, 1, 3);
            totais.Controls.Add(_erroTotais, 0, 4);
            totais.SetColumnSpan(_erroTotais, 2);

            rodape.Controls.Add(esquerda, 0, 0);
            rodape.Controls.Add(totais, 1, 0);

            _desconto.CheckedChanged += (s, e) =>
            {
                _descontoValor.Enabled = _desconto.Checked;
                _descontoReais.Enabled = _desconto.Checked;
                _descontoPercentual.Enabled = _desconto.Checked;
                if (_desconto.Checked && !_carregando)
                    _descontoValor.Focus();
                Recalcular();
            };
            _descontoValor.TextChanged += (s, e) => Recalcular();
            _descontoReais.CheckedChanged += (s, e) => Recalcular();
            _frete.TextChanged += (s, e) => Recalcular();
            _validade.CheckedChanged += (s, e) => AtualizarValidade();
            _validadeDias.ValueChanged += (s, e) => AtualizarValidade();
            _data.ValueChanged += (s, e) => AtualizarValidade();
            _observacoes.TextChanged += (s, e) => _contador.Text = _observacoes.TextLength + "/" + LimiteObservacoes;

            return rodape;
        }

        private Control CriarBotoes()
        {
            var botoes = Suspenso(new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(6) });

            _salvar = Estilo.CriarBotao("Salvar (Ctrl+S)", (s, e) => Salvar());
            _salvar.Name = "salvar";
            _salvar.Font = new Font(Font, FontStyle.Bold);
            _dicas.SetToolTip(_salvar, "Grava o orçamento (o número sai no primeiro salvamento). Atalho: Ctrl+S");
            botoes.Controls.Add(_salvar);

            // Exportar exige o orçamento salvo: se houver alterações, salva antes e avisa
            var exportacoes = new (string Nome, string Texto, string Dica, Action<string> Exportar)[]
            {
                ("copiarImagem", "Copiar imagem", "Copia a imagem do orçamento para colar no WhatsApp Web com Ctrl+V. Atalho: Ctrl+Shift+C", aviso => _acoes.CopiarImagem(_orcamento, aviso)),
                ("png", "PNG", "Salva a imagem do orçamento (PNG) na pasta de orçamentos.", aviso => _acoes.Png(_orcamento, aviso)),
                ("pdf", "PDF", "Salva o orçamento em PDF (A4) na pasta de orçamentos. Atalho: Ctrl+E", aviso => _acoes.Pdf(_orcamento, aviso)),
                ("imprimir", "Imprimir", "Mostra a prévia e imprime o orçamento em A4. Atalho: Ctrl+P", aviso => _acoes.Imprimir(_orcamento)),
                ("whatsapp", "WhatsApp", null, aviso => _acoes.WhatsApp(_orcamento, aviso))
            };

            foreach (var exportacao in exportacoes)
            {
                var botao = Estilo.CriarBotao(exportacao.Texto, (s, e) => Exportar(exportacao.Exportar));
                botao.Name = exportacao.Nome;
                if (exportacao.Dica != null)
                    _dicas.SetToolTip(botao, exportacao.Dica);
                botoes.Controls.Add(botao);
            }

            _whatsapp = (Button)botoes.Controls["whatsapp"];

            var duplicar = Estilo.CriarBotao("Duplicar", (s, e) => Duplicar());
            duplicar.Name = "duplicar";
            _dicas.SetToolTip(duplicar, DicaDuplicar);
            botoes.Controls.Add(duplicar);

            return botoes;
        }

        public const string DicaDuplicar = "Cria um orçamento novo com os mesmos cliente, entrega e itens, com a data de hoje. O original não muda.";

        /// <summary>Dica da lista à esquerda; à direita, "Saiu tudo" e o resumo (com "Controlar saídas" marcado).</summary>
        private Control CriarLinhaSaidas(Label dica)
        {
            var linha = Suspenso(new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = new Padding(0) });
            linha.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            linha.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var saidas = Suspenso(new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) });
            _saiuTudo.Name = "saiuTudoGeral";
            _saiuTudo.Visible = false;
            _saiuTudo.Margin = new Padding(3, 0, 3, 0);
            _saiuTudo.Click += (s, e) => SaiuTudo();
            _dicas.SetToolTip(_saiuTudo, "Marca que todos os itens já saíram ou foram entregues por completo.");
            saidas.Controls.Add(_resumoSaidas);
            saidas.Controls.Add(Editavel(_saiuTudo));

            linha.Controls.Add(dica, 0, 0);
            linha.Controls.Add(saidas, 1, 0);
            return linha;
        }

        private void LigarAlteracoes()
        {
            foreach (var campo in new Control[] { _nome, _endereco, _numero, _bairro, _cidade, _referencia, _receberCom, _observacoes, _descontoValor, _frete })
                campo.TextChanged += (s, e) => MarcarAlterado();

            foreach (var opcao in new[] { _cadastrado, _entrega, _descontoReais })
                opcao.CheckedChanged += (s, e) => MarcarAlterado();

            foreach (var caixa in new[] { _desconto, _validade, _mostrarCnpj, _incluirObsCliente })
                caixa.CheckedChanged += (s, e) => MarcarAlterado();

            _telefone.Alterado += (s, e) => MarcarAlterado();
            _telefoneLocal.Alterado += (s, e) => MarcarAlterado();
            foreach (var campo in new[] { _endereco, _numero, _bairro, _cidade, _referencia, _receberCom })
                campo.TextChanged += (s, e) => AoEditarEntrega();
            _telefoneLocal.Alterado += (s, e) => AoEditarEntrega();
            _telefone.Alterado += (s, e) => AtualizarWhatsApp();
            _validadeDias.ValueChanged += (s, e) => MarcarAlterado();
            _data.ValueChanged += (s, e) => MarcarAlterado();
            _data.ValueChanged += (s, e) =>
            {
                if (_carregando || _ajustandoData)
                    return;

                _dataManual = true;
                _avisoData.Visible = true;
            };
        }

        /// <summary>Muda a data pelo app (não conta como alteração à mão).</summary>
        private void DefinirData(DateTime data)
        {
            _ajustandoData = true;
            try
            {
                _data.Value = data;
            }
            finally
            {
                _ajustandoData = false;
            }
        }

        /// <summary>
        /// Orçamento novo, com a data não mexida à mão: se o dia virou desde que a tela abriu, passa para hoje.
        /// Chamado ao salvar e exportar (antes de gravar) e ao voltar para a tela.
        /// </summary>
        public void AtualizarData()
        {
            var data = DataOrcamento.Atual(_orcamento.Id != 0, _dataManual, _data.Value, Hoje);
            if (data != _data.Value.Date)
                DefinirData(data);
        }

        private void MarcarAlterado()
        {
            if (!_carregando)
                _alterado = true;
        }

        // ---------- exibição ----------

        private void Exibir(Orcamento orcamento)
        {
            // Versão antiga: a atual continua sendo a do banco (a que se edita e para onde "Voltar para a atual" leva)
            if (!orcamento.VersaoAntiga)
                _atual = orcamento;
            else if (_atual == null || _atual.Id != orcamento.Id)
                _atual = _orcamentos.ObterPorId(orcamento.Id);

            _carregando = true;
            try
            {
                _orcamento = orcamento;
                AtualizarTitulo();
                _data.Value = orcamento.Data == default(DateTime) ? Hoje : orcamento.Data;
                _dataManual = false;
                _avisoData.Visible = false;

                _clienteId = orcamento.ClienteId;
                _cadastrado.Checked = orcamento.Id == 0 || orcamento.ClienteId != null;
                _avulso.Checked = !_cadastrado.Checked;
                var cliente = _clienteId == null ? null : _clientes.ObterPorId(_clienteId.Value);
                _sugestoesClientes.DefinirTextoSemBuscar(cliente == null ? "" : ResumoCliente(cliente));
                _buscaCliente.Enabled = _cadastrado.Checked;
                MostrarAviso(cliente);
                // Orçamento que incluiu a observação do cliente: a caixa mostra a cópia guardada nele (editar o cadastro não muda)
                if (orcamento.ObsClienteImpressa != null)
                    MostrarObsCliente(orcamento.ObsClienteImpressa, true);
                _nome.Text = orcamento.CliNome;
                _telefone.Exibir(orcamento.CliTelefone);

                _retirada.Checked = orcamento.TipoEntrega == TipoEntrega.Retirada;
                _entrega.Checked = !_retirada.Checked;
                MostrarCamposEntrega();
                _endereco.Text = orcamento.EntEndereco;
                _numero.Text = orcamento.EntNumero;
                _bairro.Text = orcamento.EntBairro;
                _cidade.Text = orcamento.Id == 0 && orcamento.EntCidade == null ? _cidadePadrao : orcamento.EntCidade;
                _referencia.Text = orcamento.EntReferencia;
                _receberCom.Text = orcamento.EntReceberCom;
                _telefoneLocal.Exibir(orcamento.EntTelefoneLocal);
                AtualizarAjudasEntrega(cliente);

                _grade.Rows.Clear();
                foreach (var item in orcamento.Itens.OrderBy(item => item.Ordem))
                    AdicionarLinhaItem(item, null);
                _barra.Limpar();

                _observacoes.Text = orcamento.Observacoes ?? "";
                _contador.Text = _observacoes.TextLength + "/" + LimiteObservacoes;
                _mostrarCnpj.Checked = orcamento.MostrarCnpj;
                AtualizarCnpj();
                _validade.Checked = orcamento.ValidadeDias != null;
                _validadeDias.Value = orcamento.ValidadeDias ?? LerValidadeSugerida();

                _desconto.Checked = orcamento.DescontoTipo != null;
                _descontoPercentual.Checked = orcamento.DescontoTipo == TipoDesconto.Percentual;
                _descontoReais.Checked = !_descontoPercentual.Checked;
                _descontoValor.Text = orcamento.DescontoTipo == null ? ""
                    : orcamento.DescontoTipo == TipoDesconto.Valor ? Formatacao.Valor((long)orcamento.DescontoValor)
                    : Formatacao.Quantidade(orcamento.DescontoValor);
                _frete.Centavos = orcamento.FreteCentavos == 0 ? (long?)null : orcamento.FreteCentavos;
                AtualizarFrete();
                _controlarSaidas.Checked = orcamento.ControlarSaidas;
                DefinirSomenteLeitura(orcamento.VersaoAntiga);
                CarregarVersoes();
            }
            finally
            {
                _carregando = false;
            }

            AtualizarValidade();
            AtualizarWhatsApp();
            Recalcular();
            _alterado = false;
        }

        /// <summary>WhatsApp só com telefone; a dica mostra o número para conferir antes de abrir.</summary>
        private void AtualizarWhatsApp()
        {
            if (_whatsapp == null)
                return;

            var valido = _telefone.TentarLer(out var telefone, out var erro);
            _whatsapp.Enabled = !_somenteLeitura && !string.IsNullOrWhiteSpace(_telefone.Numero);
            _dicas.SetToolTip(_whatsapp, "Salva a imagem e abre a conversa no WhatsApp Web: é só arrastar a imagem.\n"
                + (!valido ? erro : telefone == null ? "Informe o telefone do cliente" : WhatsApp.Dica(telefone)));
        }

        private void AtualizarTitulo()
        {
            Text = _orcamento.Numero == 0 ? "Orçamento Nº — (novo)" : "Orçamento Nº " + _orcamento.NumeroExibido;
            _titulo.Text = Text;
        }

        // ---------- versões ----------

        /// <summary>Seletor ao lado do título com a atual e as antigas guardadas; só aparece com 2 ou mais versões.</summary>
        private void CarregarVersoes()
        {
            _versoes.Clear();
            if (_atual != null && _atual.Id != 0)
            {
                _versoes.Add(_atual);
                _versoes.AddRange(_orcamentos.VersoesAntigas(_atual.Id));
            }

            _mudandoVersao = true;
            try
            {
                _seletorVersao.Items.Clear();
                foreach (var versao in _versoes)
                    _seletorVersao.Items.Add(versao.NumeroExibido + (versao == _atual ? " (atual)" : ""));
                _seletorVersao.SelectedIndex = _versoes.FindIndex(versao => versao.Versao == _orcamento.Versao);
            }
            finally
            {
                _mudandoVersao = false;
            }

            _seletorVersao.Visible = _versoes.Count >= 2;
            _rotuloVersao.Visible = _seletorVersao.Visible;
        }

        public IReadOnlyList<string> VersoesNoSeletor => _seletorVersao.Items.Cast<string>().ToList();

        /// <summary>Escolhe no seletor a versão de índice <paramref name="indice"/> (0 = a atual).</summary>
        public void EscolherVersao(int indice) => _seletorVersao.SelectedIndex = indice;

        private void AoEscolherVersao()
        {
            if (_mudandoVersao || _seletorVersao.SelectedIndex < 0)
                return;

            var escolhida = _versoes[_seletorVersao.SelectedIndex];
            if (escolhida.Versao == _orcamento.Versao)
                return;

            if (!escolhida.VersaoAntiga)
            {
                VoltarParaAtual();
                return;
            }

            if (Alterado)
            {
                var resposta = PerguntarSalvar("Este orçamento tem alterações não salvas. Salvar antes de ver a versão antiga?");
                if (resposta == DialogResult.Cancel || (resposta == DialogResult.Yes && !Salvar()))
                {
                    CarregarVersoes();
                    return;
                }
            }

            Exibir(escolhida);
        }

        /// <summary>Sai da versão antiga e mostra a atual, relida do banco.</summary>
        public void VoltarParaAtual()
        {
            if (_atual == null)
                return;

            Exibir(_atual.Id == 0 ? _atual : _orcamentos.ObterPorId(_atual.Id) ?? _atual);
        }

        /// <summary>Versão antiga: campos e botões de edição desligados; Copiar imagem, PNG, PDF e Imprimir continuam.</summary>
        private void DefinirSomenteLeitura(bool somenteLeitura)
        {
            _somenteLeitura = somenteLeitura;
            foreach (var controle in _editaveis)
                controle.Enabled = !somenteLeitura;
            _grade.SomenteLeitura = somenteLeitura;
            foreach (var nome in new[] { GradeItens.ColunaMenos, GradeItens.ColunaMais, GradeItens.ColunaRemover })
                _grade.Columns[nome].Visible = !somenteLeitura;
            if (_salvar != null)
                _salvar.Enabled = !somenteLeitura;

            _faixaVersaoAntiga.Visible = somenteLeitura;
            _textoVersaoAntiga.Text = somenteLeitura
                ? "Você está vendo a versão antiga " + _orcamento.NumeroExibido + "." + (_atual == null ? "" : " A atual é a " + _atual.NumeroExibido + ".")
                : "";
            MostrarSaidas();
        }

        /// <summary>CNPJ que este orçamento usa: o guardado nele (orçamento antigo sai igual) ou, se ainda não tem, o da tela Empresa.</summary>
        private string CnpjDoOrcamento => Cnpj.Valido(_orcamento?.EmpresaCnpj) ? _orcamento.EmpresaCnpj : Cnpj.Valido(_cnpjEmpresa) ? _cnpjEmpresa : null;

        /// <summary>Sem CNPJ cadastrado a caixa fica desligada, com a dica de onde cadastrar (dica de controle desabilitado não aparece no Windows).</summary>
        private void AtualizarCnpj()
        {
            var cnpj = CnpjDoOrcamento;
            _mostrarCnpj.Enabled = cnpj != null || _mostrarCnpj.Checked;
            _dicaCnpj.Text = cnpj == null ? "Cadastre o CNPJ em Configurações → Empresa" : "(" + Cnpj.Formatar(cnpj) + ")";
        }

        private void AtualizarValidade()
        {
            _validadeDias.Enabled = _validade.Checked;
            var ate = CalculoOrcamento.DataValidade(_data.Value, _validade.Checked ? (int)_validadeDias.Value : (int?)null);
            _validadeAte.Text = ate == null ? "" : "(até " + ate.Value.ToString("dd/MM/yyyy") + ")";
        }

        // ---------- cliente ----------

        private static string ResumoCliente(Cliente cliente) => Formatacao.Codigo(cliente.Id) + " – " + cliente.Nome;

        private static string DescreverCliente(object valor)
        {
            var cliente = (Cliente)valor;
            return ResumoCliente(cliente) + (cliente.Telefone == null ? "" : " – " + Formatacao.Telefone(cliente.Telefone));
        }

        /// <summary>Preenche nome, telefone e entrega com os dados do cliente; tudo continua editável só neste orçamento.</summary>
        public void SelecionarCliente(Cliente cliente)
        {
            _clienteId = cliente.Id;
            _carregando = true;
            try
            {
                _cadastrado.Checked = true;
                _buscaCliente.Enabled = true;
            }
            finally
            {
                _carregando = false;
            }

            _sugestoesClientes.DefinirTextoSemBuscar(ResumoCliente(cliente));
            _nome.Text = cliente.Nome;
            _telefone.Exibir(cliente.Telefone);

            // Quase toda entrega vai para uma obra, não para o endereço do cadastro: a entrega começa vazia
            if (_entrega.Checked)
                LimparEntregaDoApp();

            MostrarAviso(cliente);
            AtualizarAjudasEntrega(cliente);
            MarcarAlterado();
        }

        /// <summary>Limpa a entrega (cidade padrão) só se estiver vazia ou foi preenchida pelo app sem edição depois; o que foi digitado à mão fica.</summary>
        private void LimparEntregaDoApp()
        {
            var vazia = new[] { _endereco, _numero, _bairro, _referencia, _receberCom }.All(campo => campo.Text.Trim().Length == 0)
                        && string.IsNullOrEmpty(_telefoneLocal.Numero);

            if (vazia || _entregaDoApp)
                LimparEntrega(_cidadePadrao);
        }

        private void LimparEntrega(string cidade)
        {
            _preenchendoEntrega = true;
            foreach (var campo in new[] { _endereco, _numero, _bairro, _referencia, _receberCom })
                campo.Text = "";
            _cidade.Text = cidade;
            _telefoneLocal.Exibir(null);
            _preenchendoEntrega = false;
            _entregaDoApp = false;
        }

        private void PreencherEntrega(string endereco, string numero, string bairro, string cidade, string referencia)
        {
            _endereco.Text = endereco;
            _numero.Text = numero;
            _bairro.Text = bairro;
            _cidade.Text = string.IsNullOrEmpty(cidade) ? _cidadePadrao : cidade;
            _referencia.Text = referencia;
            _endereco.Focus();
            _endereco.SelectAll();
        }

        private void AoEditarEntrega()
        {
            if (!_preenchendoEntrega)
                _entregaDoApp = false;
        }

        private void MostrarCamposEntrega()
        {
            _painelEntrega.Visible = _entrega.Checked;
            _usarCadastro.Visible = _entrega.Checked;
            _enderecosUsados.Visible = _entrega.Checked;
        }

        /// <summary>"Usar endereço do cadastro" só com cliente cadastrado que tem endereço; "Endereços usados antes" com qualquer cadastrado.</summary>
        private void AtualizarAjudasEntrega(Cliente cliente)
        {
            var cadastrado = _cadastrado.Checked && cliente != null;
            _usarCadastro.Enabled = cadastrado && !string.IsNullOrWhiteSpace(cliente.Endereco);
            _enderecosUsados.Enabled = cadastrado;
        }

        private Cliente ClienteAtual() =>
            _cadastrado.Checked && _clienteId != null ? _clientes.ObterPorId(_clienteId.Value) : null;

        private void UsarEnderecoDoCadastro()
        {
            var cliente = ClienteAtual();
            if (cliente != null)
            {
                _preenchendoEntrega = true;
                PreencherEntrega(cliente.Endereco, cliente.Numero, cliente.Bairro, cliente.Cidade, cliente.PontoReferencia);
                _preenchendoEntrega = false;
                _entregaDoApp = true;
            }
        }

        /// <summary>Lista dos endereços de entrega dos orçamentos anteriores deste cliente; ↑/↓ e Enter, ou clique.</summary>
        private void MostrarEnderecosUsados()
        {
            if (_clienteId == null || !_cadastrado.Checked)
                return;

            _menuEnderecos.Items.Clear();
            foreach (var endereco in _orcamentos.EnderecosUsados(_clienteId.Value))
            {
                var usado = endereco;
                var opcao = new ToolStripMenuItem(usado.Descricao.Replace("&", "&&"));
                opcao.Click += (s, e) => UsarEnderecoAnterior(usado);
                _menuEnderecos.Items.Add(opcao);
            }

            if (_menuEnderecos.Items.Count == 0)
                _menuEnderecos.Items.Add(new ToolStripMenuItem("Nenhum endereço de entrega em orçamentos anteriores deste cliente") { Enabled = false });

            _menuEnderecos.Show(_enderecosUsados, new Point(0, _enderecosUsados.Height));

            if (_menuEnderecos.Items[0].Enabled)
                _menuEnderecos.Items[0].Select();
        }

        private void UsarEnderecoAnterior(EnderecoEntrega endereco)
        {
            _preenchendoEntrega = true;
            PreencherEntrega(endereco.Endereco, endereco.Numero, endereco.Bairro, endereco.Cidade, endereco.Referencia);
            _receberCom.Text = endereco.ReceberCom;
            _telefoneLocal.Exibir(endereco.TelefoneLocal);
            _preenchendoEntrega = false;
            _entregaDoApp = true;
        }

        private void MostrarAviso(Cliente cliente)
        {
            var observacoes = cliente?.Observacoes;
            var temAviso = !string.IsNullOrWhiteSpace(observacoes);
            _faixaAviso.Visible = temAviso;
            _avisoCliente.Visible = temAviso;
            _avisoCliente.Text = temAviso ? "Atenção: " + EmUmaLinha(observacoes) : "";
            MostrarObsCliente(temAviso ? observacoes.Trim() : null, false);
        }

        private static string EmUmaLinha(string texto) => texto.Trim().Replace("\r\n", " · ").Replace("\n", " · ");

        /// <summary>
        /// Caixa "Incluir observação do cliente" (só com observação no cadastro, desmarcada por padrão): marcada, o texto sai no
        /// orçamento logo abaixo das observações, sem mudar o campo Observações.
        /// </summary>
        private void MostrarObsCliente(string texto, bool marcada)
        {
            _observacaoCadastro = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
            var linha = _observacaoCadastro == null ? "" : EmUmaLinha(_observacaoCadastro);
            _incluirObsCliente.Text = "Incluir observação do cliente: '" + (linha.Length > 60 ? linha.Substring(0, 59).TrimEnd() + "…" : linha) + "'";
            _dicas.SetToolTip(_incluirObsCliente, _observacaoCadastro == null ? null : "Marcada, sai no orçamento logo abaixo das observações:\n" + _observacaoCadastro);
            _incluirObsCliente.Visible = _observacaoCadastro != null;
            _incluirObsCliente.Checked = marcada && _observacaoCadastro != null;
        }

        private void AoMudarTipoCliente()
        {
            if (_carregando)
                return;

            _buscaCliente.Enabled = _cadastrado.Checked;

            if (_avulso.Checked)
            {
                _clienteId = null;
                _sugestoesClientes.DefinirTextoSemBuscar("");
                MostrarAviso(null);
                AtualizarAjudasEntrega(null);
                _nome.Focus();
            }
            else
            {
                _buscaCliente.Focus();
            }
        }

        private void CadastrarCliente()
        {
            var texto = _buscaCliente.Text.Trim();
            var cliente = new Cliente { Nome = _cadastrado.Checked && _clienteId == null && !texto.All(char.IsDigit) ? texto : Estilo.Limpo(_nome.Text) };

            if (AbrirCadastroCliente(cliente))
                SelecionarCliente(cliente);
        }

        protected virtual bool AbrirCadastroCliente(Cliente cliente)
        {
            using (var form = new FormClienteEditar(_banco, cliente))
                return form.ShowDialog(this) == DialogResult.OK;
        }

        // ---------- entrega ----------

        /// <summary>Retirada na loja não tem frete: o campo zera e fica desligado; de volta à entrega, volta a valer.</summary>
        private void AtualizarFrete()
        {
            var retirada = _retirada.Checked;
            if (retirada)
                _frete.Centavos = null;
            _frete.Enabled = !retirada;
            // Dica de controle desabilitado não aparece no Windows: vai também no painel em volta
            var dica = retirada ? "Retirada na loja não tem frete" : null;
            _dicas.SetToolTip(_frete, dica);
            _dicas.SetToolTip(_painelFrete, dica);
        }

        public bool FreteHabilitado => _frete.Enabled;

        private void AoMudarTipoEntrega()
        {
            if (_carregando)
                return;

            MostrarCamposEntrega();
            AtualizarFrete();

            // Na retirada os campos só somem (não são gravados); de volta à entrega, o que foi digitado à mão continua
            if (_entrega.Checked)
                LimparEntregaDoApp();
        }

        // ---------- itens ----------

        private static string DescreverProduto(object valor)
        {
            var produto = (Produto)valor;
            return Formatacao.Codigo(produto.Id) + " – " + produto.Nome + " – " + Formatacao.Moeda(produto.PrecoCentavos) + (produto.Unidade == null ? "" : " / " + produto.Unidade);
        }

        private static DataGridViewButtonColumn BotaoDaLinha(string nome, string texto, string dica) => new DataGridViewButtonColumn
        {
            Name = nome,
            HeaderText = "",
            Text = texto,
            UseColumnTextForButtonValue = true,
            ToolTipText = dica,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Width = 28,
            Resizable = DataGridViewTriState.False,
            FlatStyle = FlatStyle.System,
            DefaultCellStyle = { Font = new Font("Segoe UI", 10F, FontStyle.Bold), Alignment = DataGridViewContentAlignment.MiddleCenter }
        };

        /// <summary>Título "Itens" com a caixa "Controlar saídas" (desmarcada por padrão) e, embaixo, a barra de adicionar item.</summary>
        private Control CriarItens()
        {
            var itens = Suspenso(new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, Margin = new Padding(0, 4, 0, 0) });
            itens.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            var titulo = Suspenso(new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) });
            titulo.Controls.Add(Titulo("Itens"));
            titulo.Controls.Add(Editavel(_controlarSaidas));
            _dicas.SetToolTip(_controlarSaidas, "Marque para registrar o que o cliente já retirou ou o que já foi entregue.");
            _controlarSaidas.CheckedChanged += (s, e) => AoMudarControleSaidas();

            itens.Controls.Add(titulo, 0, 0);
            itens.Controls.Add(Editavel(_barra), 0, 1);
            return itens;
        }

        /// <summary>Item vindo da barra (ou de fora): entra no fim da lista. O preço do catálogo é copiado.</summary>
        public void AdicionarItem(ItemOrcamento item, Produto produto = null)
        {
            var linha = AdicionarLinhaItem(item, produto);
            // A linha nova fica marcada (e à vista): + e − já mudam a quantidade dela
            _grade.CurrentCell = linha.Cells["quantidade"];
            MarcarAlterado();
        }

        private DataGridViewRow AdicionarLinhaItem(ItemOrcamento item, Produto produto)
        {
            var linha = _grade.Rows[_grade.Rows.Add()];
            linha.Tag = produto ?? (item.ProdutoId == null ? null : new Produto { Id = item.ProdutoId.Value, Nome = item.Descricao });
            linha.Cells["codigo"].Value = item.ProdutoId == null ? null : Formatacao.Codigo(item.ProdutoId.Value);
            linha.Cells["quantidade"].Value = Formatacao.Quantidade(item.Quantidade);
            linha.Cells["unidade"].Value = item.Unidade;
            linha.Cells["descricao"].Value = item.Descricao;
            linha.Cells["unitario"].Value = Formatacao.Valor(item.UnitarioCentavos);
            _ajustandoSaida = true;
            linha.Cells[GradeItens.ColunaSaiu].Value = Formatacao.Quantidade(item.Saiu);
            _ajustandoSaida = false;
            AtualizarFalta(linha);
            return linha;
        }

        // ---------- saídas de material (só no app) ----------

        private static decimal LerQuantidade(DataGridViewRow linha, string coluna) =>
            Formatacao.TentarLerQuantidade(Texto(linha, coluna), out var valor) ? valor : 0;

        private void AtualizarFalta(DataGridViewRow linha) =>
            linha.Cells["falta"].Value = Formatacao.Quantidade(SaidaMaterial.Falta(LerQuantidade(linha, "quantidade"), LerQuantidade(linha, GradeItens.ColunaSaiu)));

        private void MostrarSaidas()
        {
            var ligado = _controlarSaidas.Checked;
            foreach (var nome in new[] { GradeItens.ColunaSaiu, "falta" })
                _grade.Columns[nome].Visible = ligado;
            // Versão antiga: mostra o que saiu, sem os botões de mudar
            foreach (var nome in new[] { GradeItens.ColunaSaiuMenos, GradeItens.ColunaSaiuMais, GradeItens.ColunaSaiuTudo })
                _grade.Columns[nome].Visible = ligado && !_somenteLeitura;
            _saiuTudo.Visible = ligado;
            _resumoSaidas.Visible = ligado;
            AtualizarResumoSaidas();
        }

        private void AtualizarResumoSaidas()
        {
            var linhas = LinhasPreenchidas().ToList();
            var completos = linhas.Count(linha => SaidaMaterial.Completo(LerQuantidade(linha, "quantidade"), LerQuantidade(linha, GradeItens.ColunaSaiu)));
            _resumoSaidas.Text = SaidaMaterial.Resumo(completos, linhas.Count);
        }

        private void AoMudarControleSaidas()
        {
            if (_carregando)
                return;

            MostrarSaidas();
            SalvarSaidas();
        }

        /// <summary>O "Já saiu" digitado fica entre 0 e a quantidade; atualiza o "Falta" e grava sem criar versão.</summary>
        private void AoMudarSaida(DataGridViewRow linha)
        {
            if (_ajustandoSaida)
                return;

            var quantidade = LerQuantidade(linha, "quantidade");
            var limitado = Formatacao.Quantidade(SaidaMaterial.Limitar(LerQuantidade(linha, GradeItens.ColunaSaiu), quantidade));
            if (Texto(linha, GradeItens.ColunaSaiu) != limitado)
            {
                _ajustandoSaida = true;
                linha.Cells[GradeItens.ColunaSaiu].Value = limitado;
                _ajustandoSaida = false;
            }

            AtualizarFalta(linha);
            AtualizarResumoSaidas();
            SalvarSaidas();
        }

        public void SaiuTudo()
        {
            foreach (var linha in LinhasPreenchidas().ToList())
                _grade.MudarSaida(linha, 0);
        }

        /// <summary>
        /// Saídas gravam na hora, sem criar versão nem contar como alteração. Com outras alterações ainda não salvas
        /// (ou orçamento novo), vão junto no próximo Salvar.
        /// </summary>
        private void SalvarSaidas()
        {
            if (_carregando || _somenteLeitura || _orcamento.Id == 0 || Alterado)
                return;

            // Sem alterações, as linhas preenchidas são os itens gravados, na mesma ordem
            var saidas = new Orcamento { Id = _orcamento.Id, ControlarSaidas = _controlarSaidas.Checked };
            var ordem = 1;
            foreach (var linha in LinhasPreenchidas())
                saidas.Itens.Add(new ItemOrcamento { Ordem = ordem++, Quantidade = LerQuantidade(linha, "quantidade"), Saiu = LerQuantidade(linha, GradeItens.ColunaSaiu) });

            _orcamentos.SalvarSaidas(saidas);
            _orcamento.ControlarSaidas = saidas.ControlarSaidas;
            for (var i = 0; i < _orcamento.Itens.Count && i < saidas.Itens.Count; i++)
                _orcamento.Itens[i].Saiu = saidas.Itens[i].Saiu;
        }

        public BarraItem Barra => _barra;

        private void AoTerminarEdicao(object sender, DataGridViewCellEventArgs e)
        {
            var linha = _grade.Rows[e.RowIndex];
            if (_grade.Columns[e.ColumnIndex].Name == "descricao" && linha.Tag is Produto produto && produto.Nome != Convert.ToString(linha.Cells["descricao"].Value))
            {
                // A descrição foi trocada à mão: o item deixa de ser do catálogo
                linha.Tag = null;
                linha.Cells["codigo"].Value = null;
            }

            MarcarAlterado();
        }

        private static string Texto(DataGridViewRow linha, string coluna) => Convert.ToString(linha.Cells[coluna].Value)?.Trim() ?? "";

        private IEnumerable<DataGridViewRow> LinhasPreenchidas() =>
            _grade.Rows.Cast<DataGridViewRow>().Where(linha => !linha.IsNewRow && Texto(linha, "descricao").Length > 0);

        /// <summary>Lê uma linha da grade; devolve falso com a mensagem se algo estiver errado.</summary>
        private static bool TentarLerItem(DataGridViewRow linha, out ItemOrcamento item, out string erro)
        {
            item = null;
            erro = null;
            var descricao = Texto(linha, "descricao");

            if (!Formatacao.TentarLerQuantidade(Texto(linha, "quantidade"), out var quantidade) || quantidade <= 0)
            {
                erro = "A quantidade de \"" + descricao + "\" precisa ser um número maior que zero (ex.: 2 ou 2,5).";
                return false;
            }

            if (!Formatacao.TentarLerCentavos(Texto(linha, "unitario"), out var unitario))
            {
                erro = "Informe o valor unitário de \"" + descricao + "\" (ex.: 12,50).";
                return false;
            }

            item = new ItemOrcamento
            {
                Quantidade = quantidade,
                Unidade = Estilo.Limpo(Texto(linha, "unidade")),
                Descricao = descricao,
                UnitarioCentavos = unitario,
                ProdutoId = (linha.Tag as Produto)?.Id,
                Saiu = SaidaMaterial.Limitar(LerQuantidade(linha, GradeItens.ColunaSaiu), quantidade)
            };
            return true;
        }

        // ---------- totais ----------

        private bool TentarLerDesconto(out TipoDesconto? tipo, out decimal valor)
        {
            tipo = null;
            valor = 0;

            if (!_desconto.Checked || _descontoValor.Text.Trim().Length == 0)
                return true;

            if (_descontoReais.Checked)
            {
                tipo = TipoDesconto.Valor;
                if (!Formatacao.TentarLerCentavos(_descontoValor.Text, out var centavos))
                    return false;
                valor = centavos;
                return true;
            }

            tipo = TipoDesconto.Percentual;
            return Formatacao.TentarLerQuantidade(_descontoValor.Text, out valor);
        }

        /// <summary>Atualiza o total de cada linha e os totais do orçamento, mostrando o que impede o cálculo.</summary>
        public void Recalcular()
        {
            if (_grade == null)
                return;

            long subtotal = 0;
            foreach (DataGridViewRow linha in _grade.Rows)
            {
                if (linha.IsNewRow)
                    continue;

                var valido = Formatacao.TentarLerQuantidade(Texto(linha, "quantidade"), out var quantidade)
                    & Formatacao.TentarLerCentavos(Texto(linha, "unitario"), out var unitario);
                var total = valido ? CalculoOrcamento.TotalItem(quantidade, unitario) : (long?)null;

                linha.Cells["total"].Value = total == null ? null : Formatacao.Valor(total.Value);
                if (total != null && Texto(linha, "descricao").Length > 0)
                    subtotal += total.Value;
                AtualizarFalta(linha);
            }
            AtualizarResumoSaidas();

            var erros = new List<string>();
            long desconto = 0;

            if (!TentarLerDesconto(out var tipo, out var valor))
            {
                erros.Add("Desconto inválido");
            }
            else
            {
                try
                {
                    desconto = CalculoOrcamento.Desconto(subtotal, tipo, valor);
                }
                catch (OrcamentoInvalidoException erro)
                {
                    erros.Add(erro.Message);
                }
            }

            if (!_frete.Valido)
                erros.Add("Frete inválido");

            var frete = _frete.Centavos ?? 0;

            _subtotal.Text = Formatacao.Moeda(subtotal);
            _descontoCalculado.Text = _desconto.Checked ? "− " + Formatacao.Moeda(desconto) : "";
            _freteExibido.Text = Formatacao.Moeda(frete);
            _total.Text = Formatacao.Moeda(CalculoOrcamento.Total(subtotal, desconto, frete));
            _erroTotais.Text = string.Join(" · ", erros);
            MarcarAlterado();
        }

        // ---------- salvar ----------

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.S:
                    Salvar();
                    return true;
                case Keys.Control | Keys.N:
                    NovoOrcamento();
                    return true;
                case Keys.Control | Keys.Shift | Keys.C:
                    CopiarImagem();
                    return true;
                case Keys.Control | Keys.P:
                    Imprimir();
                    return true;
                case Keys.Control | Keys.E:
                    ExportarPdf();
                    return true;
                case Keys.Control | Keys.F:
                    FocarBuscaCliente();
                    return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Ctrl+F: a busca é de cliente cadastrado; num avulso, volta para Cadastrado (nome e telefone ficam).</summary>
        private void FocarBuscaCliente()
        {
            if (_somenteLeitura)
                return;

            if (!_cadastrado.Checked)
                _cadastrado.Checked = true;

            _buscaCliente.Focus();
            _buscaCliente.SelectAll();
        }

        /// <summary>Termina a edição pendente da lista (célula aberta) e recalcula; falso se o valor digitado não pôde entrar.</summary>
        private bool ConfirmarEdicaoDaLista()
        {
            if (_grade.IsCurrentCellInEditMode && !_grade.EndEdit())
                return false;

            // Recalcular não é alteração (exportar sem mudar nada não pode salvar nem criar versão)
            var alterado = _alterado;
            Recalcular();
            _alterado = alterado;
            return true;
        }

        /// <summary>Confere tudo, grava (o número sai no primeiro salvamento) e devolve falso se algo impediu. Versão antiga nunca grava.</summary>
        public bool Salvar()
        {
            if (_somenteLeitura || !ConfirmarEdicaoDaLista())
                return false;

            // Já salvo e sem nenhuma alteração: não grava nada (nem cria versão idêntica)
            if (_orcamento.Id != 0 && !Alterado)
                return true;

            AtualizarData();

            // Item digitado na barra e não adicionado: entra agora (ou mostra o que falta)
            if (!_barra.Vazia && !_barra.Adicionar())
                return Recusar("O item da barra \"Adicionar item\" está incompleto: " + _barra.Erro + " Complete ou tecle Esc para limpar a barra.", _barra.CampoProduto);

            var nome = Estilo.Limpo(_nome.Text);
            if (nome == null)
                return Recusar("Informe o nome do cliente.", _nome);

            if (_cadastrado.Checked && _clienteId == null)
                return Recusar("Busque e escolha o cliente cadastrado, ou marque Avulso.", _buscaCliente);

            if (!_telefone.TentarLer(out var telefone, out var erroTelefone))
            {
                Avisar("Telefone: " + erroTelefone);
                _telefone.FocarErro();
                return false;
            }

            string telefoneLocal = null;
            if (_entrega.Checked && !_telefoneLocal.TentarLer(out telefoneLocal, out var erroTelefoneLocal))
            {
                Avisar("Telefone no local: " + erroTelefoneLocal);
                _telefoneLocal.FocarErro();
                return false;
            }

            var itens = new List<ItemOrcamento>();
            foreach (var linha in LinhasPreenchidas())
            {
                if (!TentarLerItem(linha, out var item, out var erro))
                {
                    _grade.CurrentCell = linha.Cells[erro.StartsWith("A quantidade") ? "quantidade" : "unitario"];
                    return Recusar(erro, _grade);
                }

                itens.Add(item);
            }

            if (itens.Count == 0)
                return Recusar("Inclua ao menos um item.", _grade);

            if (!_frete.Valido)
                return Recusar("Frete inválido. Use, por exemplo, 50,00.", _frete);

            if (!TentarLerDesconto(out var tipoDesconto, out var valorDesconto))
                return Recusar("Desconto inválido. Use, por exemplo, 10,00 em R$ ou 5 em %.", _descontoValor);

            if (_avulso.Checked && _orcamento.Id == 0 && !_perguntouCadastro && _configuracoes.Obter("orcamento.perguntar_cadastro_avulso") != "0")
            {
                _perguntouCadastro = true;
                if (Confirmar("Deseja cadastrar este cliente?\n\n" + nome + (telefone == null ? "" : " – " + Formatacao.Telefone(telefone))))
                    CadastrarAvulso(nome, telefone);
            }

            var orcamento = _orcamento;
            orcamento.Data = _data.Value.Date;
            orcamento.ValidadeDias = _validade.Checked ? (int)_validadeDias.Value : (int?)null;
            orcamento.ClienteId = _cadastrado.Checked ? _clienteId : null;
            orcamento.CliNome = nome;
            orcamento.CliTelefone = telefone;
            orcamento.TipoEntrega = _retirada.Checked ? TipoEntrega.Retirada : TipoEntrega.Entrega;
            orcamento.EntEndereco = _retirada.Checked ? null : Estilo.Limpo(_endereco.Text);
            orcamento.EntNumero = _retirada.Checked ? null : Estilo.Limpo(_numero.Text);
            orcamento.EntBairro = _retirada.Checked ? null : Estilo.Limpo(_bairro.Text);
            orcamento.EntCidade = _retirada.Checked ? null : Estilo.Limpo(_cidade.Text);
            orcamento.EntReferencia = _retirada.Checked ? null : Estilo.Limpo(_referencia.Text);
            orcamento.EntReceberCom = _retirada.Checked ? null : Estilo.Limpo(_receberCom.Text);
            orcamento.EntTelefoneLocal = _retirada.Checked ? null : telefoneLocal;
            orcamento.Observacoes = Estilo.Limpo(_observacoes.Text);
            orcamento.IncluirObsCliente = _observacaoCadastro != null && _incluirObsCliente.Checked;
            orcamento.ObsCliente = orcamento.IncluirObsCliente ? _observacaoCadastro : null;
            orcamento.MostrarCnpj = _mostrarCnpj.Checked;
            orcamento.EmpresaCnpj = _mostrarCnpj.Checked ? CnpjDoOrcamento : null;
            orcamento.DescontoTipo = tipoDesconto;
            orcamento.DescontoValor = valorDesconto;
            orcamento.FreteCentavos = _frete.Centavos ?? 0;
            orcamento.ControlarSaidas = _controlarSaidas.Checked;
            orcamento.Itens = itens;

            // Já enviado: as alterações viram a próxima versão (a enviada fica guardada)
            orcamento.EnviadoEm = orcamento.Id == 0 ? null : _orcamentos.ObterPorId(orcamento.Id)?.EnviadoEm;
            if (VersaoOrcamento.CriaNovaVersao(orcamento))
            {
                // A versão nova leva a data de hoje (a antiga guardada mantém a dela), salvo data escolhida à mão
                orcamento.Data = DataOrcamento.NovaVersao(_dataManual, _data.Value, Hoje);
                if (orcamento.Data != _data.Value.Date)
                    DefinirData(orcamento.Data);
                Avisar(VersaoOrcamento.AvisoNovaVersao(orcamento, !_dataManual));
            }

            try
            {
                _orcamentos.Salvar(orcamento);
            }
            catch (OrcamentoInvalidoException erro)
            {
                Avisar(erro.Message);
                return false;
            }

            _frete.Formatar();
            AtualizarTitulo();
            _atual = orcamento;
            CarregarVersoes();
            _alterado = false;
            return true;
        }

        private void CadastrarAvulso(string nome, string telefone)
        {
            var cliente = new Cliente
            {
                Nome = nome,
                Telefone = telefone,
                Endereco = _retirada.Checked ? null : Estilo.Limpo(_endereco.Text),
                Numero = _retirada.Checked ? null : Estilo.Limpo(_numero.Text),
                Bairro = _retirada.Checked ? null : Estilo.Limpo(_bairro.Text),
                Cidade = _retirada.Checked ? _cidadePadrao : Estilo.Limpo(_cidade.Text),
                PontoReferencia = _retirada.Checked ? null : Estilo.Limpo(_referencia.Text)
            };
            _clientes.Inserir(cliente);

            _clienteId = cliente.Id;
            _carregando = true;
            try
            {
                _cadastrado.Checked = true;
                _buscaCliente.Enabled = true;
                _sugestoesClientes.DefinirTextoSemBuscar(ResumoCliente(cliente));
                AtualizarAjudasEntrega(cliente);
            }
            finally
            {
                _carregando = false;
            }
        }

        private bool Recusar(string mensagem, Control campo)
        {
            Avisar(mensagem);
            campo.Focus();
            return false;
        }

        // ---------- exportar ----------

        protected virtual AcoesExportacao CriarAcoes(Banco banco) => new AcoesExportacao(banco, this);

        /// <summary>Salva antes, se for preciso (avisando na mensagem da exportação), e exporta.</summary>
        private void Exportar(Action<string> exportar)
        {
            string aviso = null;

            // A célula em edição entra antes: o que sai no arquivo é o que está na tela
            if (!ConfirmarEdicaoDaLista())
                return;

            if (Alterado || _orcamento.Id == 0)
            {
                if (!Salvar())
                    return;

                aviso = "O orçamento foi salvo (Nº " + _orcamento.NumeroExibido + ") antes de exportar.";
            }

            exportar(aviso);
        }

        public void ExportarPng() => Exportar(aviso => _acoes.Png(_orcamento, aviso));

        public void ExportarPdf() => Exportar(aviso => _acoes.Pdf(_orcamento, aviso));

        public void CopiarImagem() => Exportar(aviso => _acoes.CopiarImagem(_orcamento, aviso));

        public void Imprimir() => Exportar(aviso => _acoes.Imprimir(_orcamento));

        // ---------- novo, duplicar e fechar ----------

        /// <summary>Ctrl+N: esta janela passa a ser um orçamento em branco (pergunta antes se há alterações).</summary>
        public bool NovoOrcamento()
        {
            if (Alterado)
            {
                var resposta = PerguntarSalvar("Este orçamento tem alterações não salvas. Salvar antes de começar outro?");
                if (resposta == DialogResult.Cancel || (resposta == DialogResult.Yes && !Salvar()))
                    return false;
            }

            _perguntouCadastro = false;
            Exibir(new Orcamento { Data = Hoje });
            _buscaCliente.Focus();
            return true;
        }

        /// <summary>Esta mesma janela passa a ser um orçamento novo (sem número), com os mesmos dados e a data de hoje.</summary>
        public bool Duplicar()
        {
            if (Alterado && _orcamento.Id != 0)
            {
                var resposta = PerguntarSalvar("Salvar as alterações do orçamento Nº " + _orcamento.NumeroExibido + " antes de duplicar?");
                if (resposta == DialogResult.Cancel || (resposta == DialogResult.Yes && !Salvar()))
                    return false;
            }

            _orcamento = new Orcamento();
            _atual = _orcamento;
            _carregando = true;
            try
            {
                // Duplicar uma versão antiga dá um orçamento novo, editável
                DefinirSomenteLeitura(false);
                CarregarVersoes();
                _mostrarCnpj.Checked = false;
                AtualizarCnpj();
                _incluirObsCliente.Checked = false;
                // Duplicar não copia as saídas
                _controlarSaidas.Checked = false;
                _ajustandoSaida = true;
                foreach (DataGridViewRow linha in _grade.Rows)
                {
                    linha.Cells[GradeItens.ColunaSaiu].Value = Formatacao.Quantidade(0);
                    AtualizarFalta(linha);
                }
                _ajustandoSaida = false;
                MostrarSaidas();
            }
            finally
            {
                _carregando = false;
            }
            _perguntouCadastro = false;
            _dataManual = false;
            _avisoData.Visible = false;
            DefinirData(Hoje);
            AtualizarTitulo();
            _alterado = true;
            return true;
        }

        public override Destino Destino => Destino.Orcamento;

        public override Size TamanhoMinimo => new Size(800, 600);

        /// <summary>Ao voltar para a tela (ou para o app), o orçamento novo confere se o dia virou.</summary>
        public override void AoAtivar() => AtualizarData();

        public override bool PodeSair() =>
            PerguntarAntesDeSair(Alterado, "Este orçamento tem alterações não salvas. Salvar antes de sair?", Salvar);

        protected override bool Confirmar(string pergunta) => Confirmar(pergunta, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
    }
}
