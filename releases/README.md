# Releases · Digitalizar

Os arquivos finais de cada versão do PC ficam aqui, uma subpasta por versão (`releases/vX.Y.Z/`), fora do Git.

Cada subpasta contém:
- `Digitalizar-<v>-windows-setup.exe`: instalador do Windows
- `Digitalizar-<v>-windows.zip`: versão portátil do Windows
- `Digitalizar-<v>-linux.tar.gz`: pacote do Linux
- `checksums.sha256`: o atualizador do programa confere os downloads por ele, então **precisa ir junto na release**
- `sbom-cyclonedx.json`, `NOTAS.md` (texto da release) e `PUBLICAR.md` (passo a passo)

Tudo é gerado na máquina de quem mantém o projeto, com `tools/empacotar-pc.ps1`.
