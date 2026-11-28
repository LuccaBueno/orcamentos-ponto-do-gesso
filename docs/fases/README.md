# Plano de fases

Cada fase termina com o app compilando, testes passando e algo testável. A atualização automática vem cedo (Fase 2) de propósito: a partir dela, toda fase nova chega ao PC da loja pelo próprio botão do app.

| Fase | Arquivo | Entrega | Versão | Status |
|---|---|---|---|---|
| 0 | [FASE-00-repositorio-e-ci.md](FASE-00-repositorio-e-ci.md) | Solução, projetos, CI no GitHub | — | ✅ Concluída |
| 1 | [FASE-01-esqueleto-win7.md](FASE-01-esqueleto-win7.md) | Janela principal + diagnóstico; **teste no Windows 7** | v0.1.0 | ✅ Concluída (validada no Windows 7 da loja) |
| 2 | [FASE-02-atualizacao.md](FASE-02-atualizacao.md) | Botão de atualização + release automática | v0.9.0 / v0.9.1 | ✅ Concluída (atualização pelo botão validada na loja até a v0.9.9; antivírus não testado) |
| 3 | [FASE-03-banco-e-calculo.md](FASE-03-banco-e-calculo.md) | Banco, migrações, regras de cálculo com testes | v0.9.0 | ✅ Concluída (validada no uso real na loja) |
| 4 | [FASE-04-clientes.md](FASE-04-clientes.md) | Cadastro de clientes | v0.9.0 | ✅ Concluída (validada no uso real na loja) |
| 5 | [FASE-05-produtos.md](FASE-05-produtos.md) | Catálogo simples de produtos | v0.9.0 | ✅ Concluída (validada no uso real na loja) |
| 6 | [FASE-06-tela-orcamento.md](FASE-06-tela-orcamento.md) | Tela de orçamento completa (salvar) | v0.9.0 | ✅ Concluída (validada no uso real na loja) |
| 7 | [FASE-07-exportacao-pdf-png.md](FASE-07-exportacao-pdf-png.md) | PNG, copiar imagem, PDF e impressão (A4 retrato) | v0.9.0 | ✅ Concluída (validada no uso real na loja) |
| 8 | [FASE-08-historico.md](FASE-08-historico.md) | Histórico com filtros (data, cadastrado/avulso, frete, desconto) | v0.9.0 | ✅ Concluída (validada no uso real na loja) |
| 9 | [FASE-09-configuracoes-backup.md](FASE-09-configuracoes-backup.md) | Configurações e backup/restauração | v0.9.0 | ✅ Concluída (validada no uso real na loja) |
| 10 | [FASE-10-polimento-v1.md](FASE-10-polimento-v1.md) | Atalhos, acabamento, manual, **v1.0.0** | v0.9.2 / v1.0.0 | ✅ Concluída (v1.0.0 publicada em 28/11/2026) |

Legenda: ⬜ Pendente · 🟨 Em andamento · ✅ Concluída

**Todas as fases concluídas: v1.0.0 publicada (28/11/2026).** O app está em uso real na loja (Windows 7 SP1, 64 bits, .NET 4.8) desde 18/11/2026 e foi atualizado pelo botão até a v0.9.9 sem problemas. Não testados de fato: impressão na impressora da loja, antivírus, WhatsApp Web, pasta extra de backup e o cronômetro da Fase 6.

**Melhorias depois do uso real na loja (19/11/2026), publicadas na v0.9.4** (19/11/2026): janela única com menu lateral e tela inicial, tela Empresa com CNPJ opcional no orçamento (migração 003), data do orçamento sempre certa e barra "Adicionar item". A atualização pelo botão v0.9.3 → v0.9.4 (contra o GitHub de verdade) e v0.9.2 → v0.9.4 foi testada no PC do Lucca, com o banco migrado da versão 2 para a 3 e o backup criado. Depois saiu a **v0.9.5** (19/11/2026), só com a correção dos totais cortados na tela de orçamento. **O próximo teste na loja é a atualização pelo botão v0.9.2 → v0.9.5** e as novidades: Parte C do "Roteiro da visita à loja" em `C:\dev\orcamentos-ponto-do-gesso\docs\RELATORIO-SESSAO.md`. A v1.0.0 sai depois desse teste.

## PC da loja

| Item | Valor |
|---|---|
| Windows | 7 (uso real desde 18/11/2026) |
| Service Pack 1 | Sim |
| 32/64 bits | 64 bits |
| .NET Framework 4.8 instalado | Sim. Não vinha instalado: o app só abriu depois de instalar o 4.8 (18/11/2026). A instalação foi difícil: a mensagem do Windows aparece em inglês e é fácil baixar o 4.8.1 ou o Developer Pack, que não funcionam no Windows 7. Link direto do Runtime 4.8: https://go.microsoft.com/fwlink/?linkid=2088631 |
| Primeiro teste real (18/11/2026) | O app abriu e funcionou depois do .NET 4.8. Problemas: a pasta do app tem dezenas de DLLs que confundem; na tela de orçamento não ficou óbvio como voltar ao menu. Resposta: instalador (Inno Setup) que confere o .NET 4.8, DLLs na subpasta `lib\` e botão **Voltar ao menu** em todas as janelas (ainda não publicado) |
| Conexão HTTPS com GitHub funciona | Sim: atualização pelo botão funcionando até a v0.9.9 |
| WhatsApp Web funciona no navegador | não testado |
| Antivírus instalado | não testado |

## Fora do escopo (por enquanto)

Controle de estoque, vendas/pedidos, financeiro, nota fiscal, múltiplos PCs/sincronização, usuários e senhas, envio automático por WhatsApp.

## Decisões em aberto

Registrar aqui o que for decidido durante o desenvolvimento.

- Ordem das fases: as Fases 3 a 9 foram adiantadas; a Fase 2 veio depois delas, antes do teste no PC da loja.
- Versões da Fase 2 (07/11/2026): **v0.9.0** (completa, a que vai para a loja) e **v0.9.1** (só para testar a atualização), no lugar de v0.2.0/v0.2.1. As versões v0.2.0 a v0.8.0 não existem.
- Numeração: orçamento, cliente cadastrado e produto cadastrado têm número sequencial próprio (`0001`), começando do 1. No orçamento final só aparece o número do orçamento, discreto no rodapé; os códigos de cliente e produto ficam só no app.
- Validade: **opcional por orçamento** (desligada por padrão). Ao ligar, sugere 7 dias (configurável).
- Desconto: **opcional**, em R$ ou %, só sobre os produtos (não sobre o frete). Só aparece no PDF/PNG se aplicado.
- Status do orçamento (Pendente/Aprovado/Recusado): **a decidir** pelo Lucca.
- Licença: MIT (`C:\dev\orcamentos-ponto-do-gesso\LICENSE`).
- PDFsharp: travado na 6.2.4, a última versão MIT. A 6.5.0 passou para AGPL-3.0 (ver `C:\dev\orcamentos-ponto-do-gesso\docs\ARQUITETURA.md`).
- Fase 10 (14/11/2026): `F1` e **Ajuda → Manual do usuário** abrem o manual no GitHub pelo navegador (não vai cópia no zip); o modo de demonstração nunca fica ligado ao abrir o app; o ícone definitivo é desenhado por `C:\dev\orcamentos-ponto-do-gesso\scripts\gerar-icone.ps1` (trocar o `assets\icone.ico` se houver uma arte).
