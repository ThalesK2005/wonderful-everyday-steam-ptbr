# Wonderful Everyday: Down the Rabbit-Hole (Steam) — Tradução PT-BR

![Edição](https://img.shields.io/badge/Edi%C3%A7%C3%A3o-Steam%20(Cap%C3%ADtulo%201)-1b2838?style=flat-square&logo=steam)
![Idioma](https://img.shields.io/badge/Idioma-Portugu%C3%AAs%20(BR)-009c3b?style=flat-square)
![Progresso](https://img.shields.io/badge/Roteiros-5.352%2F5.352%20(100%25)-brightgreen?style=flat-square)
![Plataforma](https://img.shields.io/badge/Plataforma-Windows-0078d6?style=flat-square)

Patch de tradução feita por fãs para **Português do Brasil (PT-BR)** da edição **Steam** de ***Wonderful Everyday: Down the Rabbit-Hole*** (*Subarashiki Hibi ~Furenzoku Sonzai~* / *Subahibi*).

---

## O que está traduzido (e o que não está)

| Parte do jogo | Status | Detalhes |
| :--- | :---: | :--- |
| **Diálogos, narração e monólogos (Cap. 1)** | ✅ **100%** | Todas as **5.352 linhas** dos 16 roteiros da versão base da Steam traduzidas com contexto, gênero correto dos personagens e honoríficos (`-san`, `-kun`, `-chan`). |
| **Cenas extras e finais do Cap. 1** | ✅ **100%** | Incluindo todos os roteiros de `data01101.arc`, `data01900.arc` e `data01999.arc`. |
| **Poema de abertura (*Cyrano de Bergerac*)** | ⚠️ **No Backlog / abaixo** | Na tela inicial, os versos são **imagens pré-renderizadas** (em inglês). O texto traduzido aparece no **Backlog (histórico)** dentro do jogo e está disponível completo logo abaixo neste README. |
| **Menus, interface e barra inferior** | ❌ **Em inglês** | Tela inicial, menus de Salvar/Carregar, Configurações e barra inferior são arquivos de imagem (`sysgrp.arc`) e permanecem em inglês. |
| **Imagens com texto e botões de escolha** | ❌ **Em inglês** | Cartões de data/capítulo e botões gráficos de escolha (`data02999.arc`) permanecem em inglês. |
| **Acentos (`á, é, ã, ô`) e `ç` no jogo** | ⚠️ **Sem acentos na tela** | Limitação técnica do `BGI.exe` da versão Steam (2017), explicado abaixo. |
| **Capítulos 2 a 7** | ❌ **Não inclusos** | A versão base vendida na Steam contém apenas o Capítulo 1 (*Down the Rabbit-Hole*). |

---

## Poema do Início Traduzido

Como os versos da abertura do jogo aparecem em tela como imagens pré-renderizadas (em inglês), segue a tradução completa em português para acompanhar logo ao iniciar um **New Game**:

> *"Ah! Temos os bolsos cheios.*
> *Nossas amadas — fantasmas de nossas mentes,*
> *— Ilusões oníricas sopradas em bolhas de sabão!*
> *Vamos! Tomai-as,*
> *e transformai palavras de amor fingidas em verdade.*
> *Soprei meus suspiros e gemidos ao acaso;*
> *Chamem de volta todos esses pássaros amorosos errantes para o ninho.*
> *Vamos! Tomai-as.*
> *Verão que eu estava nestas linhas rimadas,*
> *— Tanto mais eloquentes quanto menos sinceras!*
> *— Tomai-as, e ponde fim a isto!"*
>
> — **Edmond Rostand**, *"Cyrano de Bergerac"*

*(Dica: dentro do jogo, se você rolar o scroll do mouse para cima logo após o poema para abrir o **Backlog / Histórico**, os versos também estarão traduzidos lá!)*

---

## Como instalar (passo a passo)

### Pré-requisitos
1. Possuir uma cópia original de ***Wonderful Everyday: Down the Rabbit-Hole*** instalada pela **Steam** (Windows).
2. Ter o **[Node.js](https://nodejs.org/)** instalado (versão **18 ou superior** — basta baixar a versão **LTS** no site oficial e avançar até concluir).

### Instalação fácil (1 clique no Windows)

1. Clique no botão verde **`<> Code`** no topo desta página e depois em **`Download ZIP`**.
2. Extraia o arquivo `.zip` em qualquer pasta do seu PC (por exemplo, na Área de Trabalho ou em Documentos).
3. **Feche o jogo** caso ele esteja aberto.
4. Dê um **duplo clique** em **`Instalar-Traducao.bat`**.
5. Aguarde aparecer a mensagem **`Instalação concluída!`** e pressione qualquer tecla para fechar a janela.
6. Abra o jogo normalmente pela **Steam** e divirta-se!

> O instalador detecta automaticamente sua pasta da Steam (em `C:\`, `D:\`, `E:\` ou `F:\`), verifica a integridade original dos arquivos e cria um **backup automático** com verificação SHA-256 em `.ptbr-steam-backup` dentro da pasta do jogo.

### Instalação manual (se o jogo estiver em outra pasta)

Se o instalador não encontrar a pasta do jogo automaticamente, abra o **PowerShell** ou **Prompt de Comando (CMD)** dentro da pasta extraída do patch e rode:

```powershell
node install.mjs install --game "CAMINHO\PARA\Wonderful Everyday Down the Rabbit-Hole"
```

**Exemplo:**
```powershell
node install.mjs install --game "E:\SteamLibrary\steamapps\common\Wonderful Everyday Down the Rabbit-Hole"
```

Outros comandos úteis:
```powershell
# Verificar se o patch está íntegro e instalado corretamente:
node install.mjs verify

# Restaurar o jogo 100% ao inglês original da Steam:
node install.mjs restore
```

---

## Como desinstalar / voltar ao original

Você pode reverter o jogo a qualquer momento de duas formas:
- **Opção 1 (1 clique):** Feche o jogo e dê um duplo clique em **`Restaurar-Original.bat`**. Ele restaura os arquivos exatos do backup original.
- **Opção 2 (pela Steam):** Clique com o botão direito no jogo na Biblioteca da Steam → **Propriedades** → **Arquivos Instalados** → **Verificar integridade dos arquivos**.

---

## Por que o texto no jogo fica sem acentos e `ç`?

O executável `BGI.exe` da edição **Steam (2017)** foi compilado para **Shift-JIS (CP932)** (uma codificação japonesa que não possui acentos do português) e usa internamente a fonte `MS Gothic` para qualquer caractere fora do ASCII básico — o que faz letras acentuadas aparecerem como caracteres japoneses (katakana) ou corrompidos.

Para manter a tradução **100% jogável, limpa e sem modificar `BGI.exe`**:
- O instalador aplica por padrão o modo **ASCII limpo**, removendo acentos apenas na hora de gravar os arquivos do jogo (ex.: `coração` → `coracao`, `não` → `nao`).
- Todos os textos completos **com acentos e `ç` em UTF-8** estão preservados intactos em [`patch-manifest.json`](./patch-manifest.json) e na pasta [`translations/`](./translations/), prontos para revisão da comunidade ou uso futuro em builds/wrappers UTF-8.

---

## Problemas comuns (FAQ)

- **`'node' não é reconhecido como um comando interno ou externo`**
  → Instale o [Node.js (LTS)](https://nodejs.org/) e, depois de instalar, abra novamente o `Instalar-Traducao.bat`.
- **`Pasta do jogo não detectada automaticamente`**
  → Use o comando manual com `--game "caminho\da\pasta"` mostrado acima (é a pasta que contém `BGI.exe`).
- **`Feche o jogo (BGI.exe) antes de instalar ou restaurar`**
  → Encerre o jogo completamente antes de rodar o instalador ou o restaurador.
- **`Roteiro incompatível (SHA-256 diferente do esperado)`**
  → Você provavelmente já tem outro patch instalado ou arquivos modificados. Use **Verificar integridade dos arquivos** na Steam antes de aplicar esta tradução.

---

## Estrutura do repositório e contribuições

- `Instalar-Traducao.bat` / `Restaurar-Original.bat` — Atalhos de 1 clique para Windows
- `install.mjs` — Instalador autônomo (zero dependências externas)
- `patch-manifest.json` — Manifesto de ponteiros + textos PT-BR em UTF-8
- `translations/` — Todos os **16 roteiros** em JSON legível (EN + PT-BR lado a lado)
- `glossary.json` — Glossário de personagens, gênero gramatical, termos e referências literárias

Encontrou algum erro de tradução, gênero ou digitação? Fique à vontade para abrir uma **Issue** ou enviar um **Pull Request** editando os arquivos em [`translations/`](./translations/)!

---

## Aviso legal

Este é um projeto de fãs sem fins lucrativos. **Nenhum arquivo, executável, imagem, áudio ou roteiro original protegido por direitos autorais é distribuído neste repositório** — o instalador apenas aplica um patch de ponteiros sobre a sua cópia original instalada via Steam. Todos os direitos sobre *Wonderful Everyday: Down the Rabbit-Hole* (*Subarashiki Hibi*) pertencem à **KeroQ** / **Frontwing**.
