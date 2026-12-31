# Ticket #7 — rota preparada, sem build e sem commit

Preparação em 31/12/2026. Script: `tools/ticket7_build.sh` (Bash + Python 3, git e tar).
Os campos de caminho/nome do pedido vieram vazios; adotados estes dois arquivos.

## Origem da 435 e evidência

- Diário canônico `docs/ia/diario.sqlite3`, entradas **4280–4283**, consultáveis com `python3 tools/ai_diary.py show --id 4281`: macOS ARM64, 12 cenas, build435, **20,8s**; APK IL2CPP ARM64, versionCode435, ~536 MB, SHA256 `22ca887f953db9252fd5024cf6dc5e51bc6ea460d4c8f6f4aea9e2eda50a636e`. SQLite não tem números de linha; os IDs são a referência estável.
- #4283 associa a rodada ao commit **c30119138057980d7e0b0ee40e9b0dd13103c765**. O script exporta esse snapshot com `git archive`, mesmo que a branch atual esteja no Ticket8. `--ref` permite escolher explicitamente outro commit. Não copia alterações locais nem muda branch.
- Android: `Assets/Scripts/Editor/Build/AndroidCiBuild.cs:21` define menu **YunaLegend/Build/Android - APK de teste**; `:42` define `YunaLegend.EditorScripts.AndroidCiBuild.Build`; `:64–83` impõe IL2CPP/ARM64, APK debug, minSdk25, target automático, versão por `YUNA_ANDROID_VERSION_CODE`; `:130–139` lê `YUNA_ANDROID_OUTPUT`.
- macOS: `Assets/Scripts/Editor/Build/MacCiBuild.cs:13–14` define menu **YunaLegend/Build/macOS - Apple Silicon de teste** e `YunaLegend.EditorScripts.MacCiBuild.Build`; `:21–42` lê `YUNA_MAC_OUTPUT`/`YUNA_MAC_BUILD_NUMBER`, usa ARM64/Mono; `:57–58` registra duração.
- Ambos usam as cenas habilitadas: `AndroidCiBuild.cs:104–127`, com TitleScreen em primeiro. `ProjectSettings/EditorBuildSettings.asset:8–43` lista as 12 cenas; Teatro em `:39`, atalho dança em `:42` (`Assets/Scenes/TheatreDance_Gameplay.unity`). Não é build de uma única cena.
- `Assets/Scripts/Editor/Theatre/TheatrePreviewBuild.cs:12–15` é outra rota: reconstrói a cena antes de Android. Não é necessário usá-la para substituir assets; o script usa diretamente os métodos CI, preservando as cenas aprovadas.
- Versão instalada e configurada: Unity **6000.3.28f1**, `ProjectSettings/ProjectVersion.txt:1–2`. Executável encontrado em `/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity`.

Os logs históricos `/tmp/unity-435-mac.log` e `/tmp/unity-435-android.log` citados em #4281 já não existem neste ambiente; o diretório local `Build/TeatroDancaRefino435` também não estava disponível. Portanto os métodos/comandos abaixo são uma **reconstrução reproduzível a partir dos fontes e diário**, não uma transcrição comprovada da linha de comando original. Não foi possível confirmar se o operador original usou menu ou batchmode. Não há diretório `BuildScripts` neste checkout; os builders reais estão em `Assets/Scripts/Editor/Build`.

## Aplicação do FBX e PNG

Escolher explicitamente `--dancer yuna|azul|amarela`:

| Dançarina | FBX em `Assets/Art/Theatre/Resources/TheatreDance/Models/` | PNG em `Models/Textures/` |
|---|---|---|
| yuna | yuna-rigada.fbx | yuna_albedo.png |
| azul | azul-rigada.fbx | azul_albedo.png |
| amarela | amarela-rigada.fbx | amarela_albedo.png |

Tabela canônica: `Assets/Scripts/Editor/Theatre/TheatreDance3DImporter.cs:17–27`. Copiar somente os bytes dos dois arquivos, preservando os `.meta` do destino, dos materiais e prefabs. Não trazer `.meta` do Tob. O script exige PNG com cabeçalho 2048×2048 e calcula SHA256 dos arquivos copiados; a validade geométrica do FBX será verificada pela Unity futuramente.

`Dancer*.prefab` são variantes do modelo importado: por exemplo `Models/DancerAzul.prefab:83` contém `m_SourcePrefab` com GUID do FBX, e `:67–70` referencia o AnimatorController. O material vem do remapeamento do importador: `Models/yuna-rigada.fbx.meta:5–11` aponta ao GUID `d6e07dbf689c3458dac390d0f5403999` de `Materials/yuna_3d.mat.meta:2`. O material referencia a textura por GUID `dc94b49a9bfed4f5c8e47b342b48dd18`, em `Materials/yuna_3d.mat:42–43` e `:66–67`; confirmado em `Textures/yuna_albedo.png.meta:2`. Os outros dois seguem a mesma cadeia, com seus próprios GUIDs. Assim, não é uma referência direta do prefab ao PNG: **prefab → FBX/remap → material → textura**.

Substituir PNG mantendo `.meta` e nome preserva referências; o novo albedo precisa corresponder ao UV do novo FBX. Substituir FBX mantendo `.meta` preserva seu GUID, porém **não garante IDs internos, ossos, avatar, nomes de material ou hierarquia**. Apagar/recriar `.meta`, renomear sem preservar a referência, ou copiar com outro nome quebra a ligação ou deixa a arte antiga em uso. A calibração de pés/overrides existentes também depende da estrutura.

Ao abrir a cópia, a Unity importa os assets e dependências; como não há `Library`, ocorrerá importação completa. Configuração esperada do PNG: Default, sRGB, mipmaps, limite2048, Bilinear/Clamp/compressão (`TheatreDance3DImporter.cs:170–177`). FBX: Humanoid com avatar válido, sem animação embutida, remap para material externo (`:239–255`). O script preserva as configurações aprovadas dos `.meta`.

Se o Tob mudar a estrutura, **interromper a rota antes de build e ajustar/validar os prefabs na cópia**. Existe `TheatreDance3DImporter.ImportAll` e menu em `:95–96`; ele valida avatar (`:124–126`), reimporta animações, recria controller e três prefabs (`:130–158`, `:377–408`). Não executá-lo automaticamente: pode sobrescrever controller, rotações/calibração e escolhas aprovadas. A rota preparada presume FBX compatível com a estrutura atual; ainda não há asset novo para comprovar isso.

## Comandos preparados

Comando exato para repetir o teste já executado (assets existentes como fixtures):

```bash
bash tools/ticket7_build.sh --repo /Users/sergio/repos/UNITY-YunaLegend-teatro \
  --fbx /Users/sergio/repos/UNITY-YunaLegend-teatro/Assets/Art/Theatre/Resources/TheatreDance/Models/azul-rigada.fbx \
  --png /Users/sergio/repos/UNITY-YunaLegend-teatro/Assets/Art/Theatre/Resources/TheatreDance/Models/Textures/azul_albedo.png \
  --dancer azul --name TeatroDancaTicket7DryRun --version 436 --dry-run
```

Quando chegarem os arquivos, substituir os dois caminhos e selecionar a dançarina correta. Exemplo preparado para futura execução, **não executado**:

```bash
bash tools/ticket7_build.sh --repo /Users/sergio/repos/UNITY-YunaLegend-teatro \
  --fbx /tmp/tob/azul-rigada.fbx --png /tmp/tob/azul_albedo.png \
  --dancer azul --name TeatroDancaRefino436 --version 436 --target both
```

Acrescentar `--dry-run` continua sendo a opção para apenas preparar/ver os comandos. Cada chamada cria uma pasta nova `/tmp/ticket7-*`; nunca reutiliza ou altera o checkout oficial. Saídas: `project/Build/NOME/Mac/NOME.app` e `project/Build/NOME/Android/NOME.apk`; logs Unity `mac.log`/`android.log` e manifesto/comandos `route.log` na pasta temporária. Falha do Unity encerra o script com código não zero. Não faz ZIP, commit, publicação nem cópia de volta.

## Tempos e riscos

20,8s é o tempo observado do BuildPipeline macOS435 (#4281), não da importação completa. #4280→#4281 abrange cerca de2min36s para o passo de empacotamento conjunto, sem discriminar Android; não há duração Android individual comprovada. Uma cópia sem Library e com Gradle novo levará mais tempo; não usar20,8s como previsão total. Reservar espaço para fontes, Library, cache Gradle, temporários e os dois players. Android Build Support/SDK/NDK/JDK, suporte macOS, licença Unity e resolução dos pacotes são pré-requisitos ainda não exercitados. Downloads Gradle/UPM podem exigir rede. O script isola `GRADLE_USER_HOME`/`TMPDIR` e limpa variáveis YUNA herdadas; não herda `.utmp`/Library do checkout. Licenciamento/configurações globais da Unity continuam externos à cópia. Imports/pacotes não foram executados nesta preparação.

## Validação efetivamente executada

- `bash -n tools/ticket7_build.sh`: exit0.
- Dry-run acima: exit0; exportou o snapshot435, copiou FBX/PNG existentes para a cópia temporária, preservou ambos os `.meta`, emitiu comandos para os dois alvos e parou antes de iniciar Unity. Valida sintaxe Python pelo próprio caminho executado.
- Não executados: Unity, reimportação, testes de cena, build, gameplay e commit. Assets novos do Tob ainda não disponíveis. Este resultado comprova preparação/cópia e geração dos comandos; não comprova compatibilidade dos assets futuros nem sucesso de build.

Saída integral do dry-run:

```text
SOURCE_COMMIT=c30119138057980d7e0b0ee40e9b0dd13103c765
WORKDIR=/private/tmp/ticket7-ofayy324
ASSET=Assets/Art/Theatre/Resources/TheatreDance/Models/azul-rigada.fbx SHA256=bc03bcb49c18f86243c7fb854ce1eab9096ee42826aea9daaf9a93978898a8f2 META_PRESERVED=yes
ASSET=Assets/Art/Theatre/Resources/TheatreDance/Models/Textures/azul_albedo.png SHA256=dc08b2e66ee9901ea4750d78b831f010c52450724c2fd60e38187a8495b1860e META_PRESERVED=yes
TMPDIR=/private/tmp/ticket7-ofayy324/tmp GRADLE_USER_HOME=/private/tmp/ticket7-ofayy324/gradle YUNA_MAC_OUTPUT=/private/tmp/ticket7-ofayy324/project/Build/TeatroDancaTicket7DryRun/Mac/TeatroDancaTicket7DryRun.app YUNA_MAC_BUILD_NUMBER=436 /Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit -projectPath /private/tmp/ticket7-ofayy324/project -buildTarget StandaloneOSX -executeMethod YunaLegend.EditorScripts.MacCiBuild.Build -logFile /private/tmp/ticket7-ofayy324/mac.log
TMPDIR=/private/tmp/ticket7-ofayy324/tmp GRADLE_USER_HOME=/private/tmp/ticket7-ofayy324/gradle YUNA_ANDROID_OUTPUT=/private/tmp/ticket7-ofayy324/project/Build/TeatroDancaTicket7DryRun/Android/TeatroDancaTicket7DryRun.apk YUNA_ANDROID_VERSION_CODE=436 /Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit -projectPath /private/tmp/ticket7-ofayy324/project -buildTarget Android -executeMethod YunaLegend.EditorScripts.AndroidCiBuild.Build -logFile /private/tmp/ticket7-ofayy324/android.log
DRY_RUN_STOP_BEFORE_UNITY
```
