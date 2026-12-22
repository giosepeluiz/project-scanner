# Gera os arquivos da versão do PC em releases\v<versão>: portátil e instalador do Windows, pacote do Linux, checksums.sha256 e SBOM.
# Uso (no Windows, sem instalar nada):  powershell -ExecutionPolicy Bypass -File tools\empacotar-pc.ps1
# A versão é lida de src\Janela.cs. Os arquivos NÃO vão para o git: são anexados à release do GitHub.
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot
$v = [regex]::Match([IO.File]::ReadAllText("$raiz\src\Janela.cs"), 'AssemblyVersion\("(\d+\.\d+\.\d+)').Groups[1].Value
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$tmp = Join-Path ([IO.Path]::GetTempPath()) "Digitalizar-build-$v-$PID"     # disco local: numa pasta sincronizada o pacote pode sair cortado
New-Item -ItemType Directory -Force "$tmp\saida" | Out-Null
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

function New-Exe([string]$saida, [string]$idiomas, [string[]]$extra) {
    $a = @('/nologo', '/target:winexe', '/optimize+', '/nowarn:0649', "/out:$saida", "/win32icon:$raiz\src\Digitalizar.ico",
        "/resource:$raiz\src\Digitalizar.ico,Digitalizar.ico", "/resource:$idiomas,idiomas.tsv",
        "/resource:$raiz\src\fontes\Ubuntu-Regular.ttf,Ubuntu-Regular.ttf", "/resource:$raiz\src\fontes\Ubuntu-Bold.ttf,Ubuntu-Bold.ttf")
    foreach ($t in 16, 20, 24, 32, 40, 48, 64) { $a += "/resource:$raiz\src\icones\Digitalizar_$t.png,ico_$t.png" }
    foreach ($r in 'System.Windows.Forms', 'System.Drawing', 'Microsoft.CSharp', 'System.Core', 'System', 'System.IO.Compression', 'System.IO.Compression.FileSystem') { $a += "/r:$r.dll" }
    & $csc ($a + $extra + "$raiz\src\*.cs")
    if ($LASTEXITCODE) { throw "csc falhou em $saida" }
}

function New-Zip([string]$zip, $itens) {      # itens: nome no pacote -> arquivo
    $z = [IO.Compression.ZipFile]::Open($zip, 'Create')
    try { foreach ($n in $itens.Keys) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $itens[$n], $n, 'Optimal') } } finally { $z.Dispose() }
}

"Digitalizar $v"
New-Exe "$tmp\Digitalizar.exe" "$raiz\src\idiomas.tsv" @('/main:Digitalizar.Programa')
$base = [ordered]@{ 'Digitalizar.exe' = "$tmp\Digitalizar.exe"; 'LICENSE' = "$raiz\LICENSE"; 'LICENCA-FONTE-UBUNTU.txt' = "$raiz\src\fontes\LICENCA-FONTE-UBUNTU.txt" }

# instalador: leva o programa dentro, com o SHA-256 para conferir antes de instalar
New-Zip "$tmp\pacote.zip" $base
[IO.File]::WriteAllText("$tmp\pacote.sha256", (Get-FileHash "$tmp\pacote.zip" -Algorithm SHA256).Hash.ToLower())
New-Exe "$tmp\saida\Digitalizar-$v-windows-setup.exe" "$raiz\installer\idiomas.tsv" @('/main:Digitalizar.Instalador', "/resource:$tmp\pacote.zip,pacote.zip",
    "/resource:$tmp\pacote.sha256,pacote.sha256", "/resource:$raiz\LICENSE,LICENSE", "$raiz\installer\*.cs")

# portátil: o arquivo em data\ avisa o programa para guardar as configurações na própria pasta
[IO.File]::WriteAllText("$tmp\portatil.txt", "Esta e a versao portatil do Digitalizar: as configuracoes ficam nesta pasta (config.ini).`r`nSe este arquivo for apagado, elas passam a ficar em %APPDATA%\Digitalizar.`r`n")
$win = [ordered]@{} + $base; $win['data/portatil.txt'] = "$tmp\portatil.txt"
New-Zip "$tmp\saida\Digitalizar-$v-windows.zip" $win        # o atualizador das versões antigas procura este nome

# Linux: o mtree dá a permissão de execução, que o Windows não guarda
$m = @('#mtree', 'Digitalizar type=dir mode=755 uid=0 gid=0', 'Digitalizar/icones type=dir mode=755 uid=0 gid=0')
$lin = [ordered]@{} + $base
foreach ($s in 'digitalizar.sh', 'instalar-atalho.sh') { [IO.File]::WriteAllText("$tmp\$s", [IO.File]::ReadAllText("$raiz\src\$s").Replace("`r`n", "`n")); $lin[$s] = "$tmp\$s" }
$lin['icones/Digitalizar_64.png'] = "$raiz\src\icones\Digitalizar_64.png"
New-Item -ItemType Directory -Force "$tmp\lin\icones" | Out-Null
foreach ($n in $lin.Keys) { Copy-Item $lin[$n] "$tmp\lin\$n"; $m += "Digitalizar/$n type=file mode=$(if ($n -like '*.sh') { 755 } else { 644 }) uid=0 gid=0 contents=lin/$n" }
[IO.File]::WriteAllText("$tmp\lin.mtree", ($m -join "`n") + "`n")
Push-Location $tmp
try { & "$env:WINDIR\System32\tar.exe" -czf "saida\Digitalizar-$v-linux.tar.gz" '@lin.mtree'; if ($LASTEXITCODE) { throw 'tar falhou' } } finally { Pop-Location }

$sbom = [ordered]@{ bomFormat = 'CycloneDX'; specVersion = '1.5'; version = 1
    metadata = [ordered]@{ timestamp = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ'); component = [ordered]@{ type = 'application'; name = 'Digitalizar'; version = $v; licenses = @(@{ license = @{ id = 'MIT' } }) } }
    components = @([ordered]@{ type = 'library'; name = 'Ubuntu Font Family'; description = 'Fonte embutida (Regular e Bold)'; licenses = @(@{ license = @{ name = 'Ubuntu Font Licence 1.0' } }) }) }
[IO.File]::WriteAllText("$tmp\saida\sbom-cyclonedx.json", ($sbom | ConvertTo-Json -Depth 8))
$somas = Get-ChildItem "$tmp\saida" -File | Sort-Object Name | ForEach-Object { (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower() + '  ' + $_.Name }
[IO.File]::WriteAllText("$tmp\saida\checksums.sha256", ($somas -join "`n") + "`n")

$dest = "$raiz\releases\v$v"
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item "$tmp\saida\*" $dest -Force
Get-ChildItem "$tmp\saida" -File | ForEach-Object { if ((Get-FileHash $_.FullName).Hash -ne (Get-FileHash "$dest\$($_.Name)").Hash) { throw "cópia diferente: $($_.Name)" } }
Remove-Item -Recurse -Force $tmp
Get-ChildItem $dest | Format-Table Name, Length -AutoSize
$somas
