# WPF arayuz akis testi + ekran goruntuleri (UI Automation ile, ek arac gerektirmez).
# Uygulamayi acar ve gercek bir kullanici gibi: urun/bayi secer, iki satirli siparis olusturur,
# stogu yetmeyen #17'yi gondermeye calisir (hata beklenir), #16'yi gonderir, raporlari acar
# ve ornek ERP CSV'sini ice aktarir. Her adimda docs/screenshots altina goruntu kaydeder.
#
# On kosul : API calisiyor olmali (dotnet run --project src/StokSiparis.Api) ve cozum derlenmis olmali.
# Dikkat   : Veritabanini degistirir. Bittikten sonra .\database\kur.ps1 ile sifirlayin.
# Kullanim : powershell -ExecutionPolicy Bypass -File .\docs\ui-akis-testi.ps1
param([string]$Repo = (Resolve-Path "$PSScriptRoot\..").Path)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class W {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, IntPtr e);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
"@
[W]::SetProcessDPIAware() | Out-Null
$A = [System.Windows.Automation.AutomationElement]
$CT = [System.Windows.Automation.ControlType]
$Scope = [System.Windows.Automation.TreeScope]

$shots = Join-Path $Repo 'docs\screenshots'
$exe = Join-Path $Repo 'src\StokSiparis.Wpf\bin\Debug\net10.0-windows\StokSiparis.Wpf.exe'
$proc = Start-Process $exe -PassThru
Start-Sleep 4; $proc.Refresh()
$hwnd = $proc.MainWindowHandle
$root = $A::FromHandle($hwnd)

function Cond($prop, $val) { New-Object System.Windows.Automation.PropertyCondition($prop, $val) }
function All($el, $type) { $el.FindAll($Scope::Descendants, (Cond $A::ControlTypeProperty $type)) }
function ByName($name, $type, $el = $root) {
    $c = New-Object System.Windows.Automation.AndCondition((Cond $A::NameProperty $name), (Cond $A::ControlTypeProperty $type))
    $r = $el.FindFirst($Scope::Descendants, $c); if (-not $r) { throw "Bulunamadi: $name" }; $r
}
function ById($id) { $r = $root.FindFirst($Scope::Descendants, (Cond $A::AutomationIdProperty $id)); if (-not $r) { throw "Bulunamadi: $id" }; $r }
function Click($el) {
    [W]::SetForegroundWindow($hwnd) | Out-Null
    $p = $el.GetClickablePoint()
    [W]::SetCursorPos([int]$p.X, [int]$p.Y) | Out-Null; Start-Sleep -Milliseconds 150
    [W]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); [W]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 400
}
function Invoke-El($el) { $el.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 800 }
function Select-El($el) { $el.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select(); Start-Sleep -Milliseconds 1200 }
function Set-Text($el, $text) { $el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($text); Start-Sleep -Milliseconds 300 }
function Tab($name) { Select-El ((All $root $CT::TabItem) | Where-Object { $_.Current.Name.Trim() -eq $name } | Select-Object -First 1); Start-Sleep 1 }
function Rows() { (All $root $CT::DataGrid)[0].FindAll($Scope::Children, (Cond $A::ControlTypeProperty $CT::DataItem)) }
function Pick-Combo($combo, $index) {
    $combo.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand(); Start-Sleep -Milliseconds 500
    $items = $combo.FindAll($Scope::Descendants, (Cond $A::ControlTypeProperty $CT::ListItem))
    $items[$index].GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    $combo.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Collapse(); Start-Sleep -Milliseconds 500
}
function Banner() {
    $texts = All $root $CT::Text | ForEach-Object { $_.Current.Name }
    $texts | Where-Object { $_ -match 'gönderil|oluşturuldu|yetersiz|satır okundu|bağlanılamadı|kaydedildi' } | Select-Object -First 1
}
function Answer-MessageBox($title, $button) {
    # MessageBox acildiginda odak ondadir; varsayilan dugme "Evet" -> Enter yeterli
    Start-Sleep -Milliseconds 1500
    [W]::keybd_event(0x0D, 0, 0, [IntPtr]::Zero); [W]::keybd_event(0x0D, 0, 2, [IntPtr]::Zero)
    Start-Sleep 3
}function Shot($name) {
    $r = New-Object W+RECT; [W]::GetWindowRect($hwnd, [ref]$r) | Out-Null
    $bmp = New-Object System.Drawing.Bitmap(($r.Right - $r.Left), ($r.Bottom - $r.Top))
    $g = [System.Drawing.Graphics]::FromImage($bmp); $hdc = $g.GetHdc()
    [W]::PrintWindow($hwnd, $hdc, 2) | Out-Null; $g.ReleaseHdc($hdc)
    $bmp.Save((Join-Path $shots "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $bmp.Dispose()
}

try {
    # 1) Urunler: GPU-PX-P60 sec (kritik), hareketleri gorunsun
    Tab 'Ürünler'
    Select-El (Rows)[2]
    Start-Sleep 1
    "Urun secildi, form basligi: " + (All $root $CT::Group | ForEach-Object { $_.Current.Name } | Where-Object { $_ -like '*Düzenle*' })
    Shot '01-urunler'

    # 2) Bayiler
    Tab 'Bayiler'
    Select-El (Rows)[1]
    Shot '02-bayiler'

    # 3) Yeni siparis: bayi + iki satir (biri stoktan fazla)
    Tab 'Yeni Sipariş'
    Pick-Combo (ById 'DealerCombo') 2
    Pick-Combo (ById 'ProductCombo') 3      # GPU-PX-P70 (stok 5)
    Set-Text (ById 'QuantityBox') '2'
    Invoke-El (ByName 'Satır Ekle' $CT::Button)
    Pick-Combo (ById 'ProductCombo') 1      # CPU-MV-M7 (stok 6)
    Set-Text (ById 'QuantityBox') '8'
    Invoke-El (ByName 'Satır Ekle' $CT::Button)
    Set-Text (ById 'NoteBox') 'Yıl sonu kampanyası siparişi'
    "Yeni siparis satir sayisi: " + (Rows).Count
    Shot '03-yeni-siparis'
    Invoke-El (ByName 'Siparişi Kaydet' $CT::Button)
    Start-Sleep 2
    "Kayit sonrasi secili sekme: " + ((All $root $CT::TabItem) | Where-Object { $_.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected } | ForEach-Object { $_.Current.Name })

    # 4) Siparisler: #17 sec (stok yetersiz satirlar kirmizi), Gonder -> hata bekleniyor
    $rows = Rows
    "Ilk satir: " + $rows[0].Current.Name
    Select-El $rows[2]
    Shot '04-siparisler'
    Click (ByName 'Gönder' $CT::Button)
    Answer-MessageBox 'Siparişi Gönder' 'Evet'
    "Siparis 17 gonderim sonucu: " + (Banner)
    Shot '04b-stok-yetersiz'

    # #16 (Hazirlaniyor) gonder -> basarili olmali
    Select-El (Rows)[3]
    Click (ByName 'Gönder' $CT::Button)
    Answer-MessageBox 'Siparişi Gönder' 'Evet'
    "Siparis 16 gonderim sonucu: " + (Banner)

    # 5) Raporlar
    Tab 'Raporlar'
    Start-Sleep 1
    Shot '05-raporlar'

    # 6) ERP ice aktarma: dosya penceresinden ornek CSV'yi sec
    Tab 'ERP İçe Aktarma'
    Click (ByName 'Dosya Seç...' $CT::Button)
    Start-Sleep 2
    Add-Type -AssemblyName System.Windows.Forms
    [System.Windows.Forms.SendKeys]::SendWait((Join-Path $Repo 'samples\erp-urun-aktarim.csv') + '{ENTER}')
    Start-Sleep 2
    Invoke-El (ByName 'İçe Aktar' $CT::Button)
    Start-Sleep 2
    "Ice aktarma sonucu: " + (Banner)
    Shot '06-erp-ice-aktarma'
}
finally {
    Start-Sleep 1
    $proc.CloseMainWindow() | Out-Null
    Start-Sleep 1
    if (-not $proc.HasExited) { $proc.Kill() }
}
