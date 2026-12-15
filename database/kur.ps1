# Veritabanini sifirdan kurar (tablolar + view/SP + ornek veri).
# Kullanim:  .\database\kur.ps1
#            .\database\kur.ps1 -Server "(localdb)\MSSQLLocalDB"
param([string]$Server = ".\SQLEXPRESS")

$ErrorActionPreference = "Stop"
$files = @(
    "00_create_database.sql",
    "01_tables.sql",
    "02_views_procedures.sql",
    "03_seed_data.sql"
)

foreach ($file in $files) {
    Write-Host "Calistiriliyor: $file"
    # -E: Windows oturumuyla baglan, -b: hata olursa dur, -I: QUOTED_IDENTIFIER ON (SSMS gibi),
    # -f 65001: dosyayi UTF-8 oku (Turkce karakterler)
    sqlcmd -S $Server -E -b -I -f 65001 -i (Join-Path $PSScriptRoot $file)
    if ($LASTEXITCODE -ne 0) { throw "$file hata verdi." }
}

Write-Host "Veritabani hazir: StokSiparisDb ($Server)"
