# Script tải ảnh thật và thêm sản phẩm mới vào DB
# Chạy: powershell -ExecutionPolicy Bypass -File download_and_seed.ps1

$dest = "C:\Users\Admin\LyThuyetWeb\wwwroot\product\images"

# ========== YONEX PRODUCTS (từ Shopify CDN) ==========
$yonexImages = @(
    # Vợt
    @{name="yonex_ax100_game_va.jpg"; url="https://cdn.shopify.com/s/files/1/0710/8457/2893/files/ALL_AX100GVA_452-2.jpg?v=1758874663&width=800"},
    @{name="yonex_ax100zz_va.jpg"; url="https://cdn.shopify.com/s/files/1/0710/8457/2893/files/ALL_AX100ZVA_452-2.jpg?v=1758753623&width=800"},
    @{name="yonex_astrox_nextage.png"; url="https://cdn.shopify.com/s/files/1/0710/8457/2893/files/AX-NX_BLACKGREEN_-Photoroom.png?v=1757360622&width=800"},
    @{name="yonex_nanoflare_nextage.jpg"; url="https://cdn.shopify.com/s/files/1/0710/8457/2893/files/NFNT_White_Gray_1.jpg?v=1740595516&width=800"},
    # Giày
    @{name="yonex_65z4_white.jpg"; url="https://cdn.shopify.com/s/files/1/0710/8457/2893/files/ALL_SHB65Z4M_011-1.jpg?v=1779146998&width=800"},
    # Túi
    @{name="yonex_gearlogic_backpack.jpg"; url="https://cdn.shopify.com/s/files/1/0710/8457/2893/files/INT_BA72612EX_147-1.jpg?v=1773255255&width=800"}
)

# ========== LI-NING PRODUCTS (từ hstatic CDN) ==========
$liningUrls = @(
    "https://liningbadminton.vn/products/khung-vot-cau-long-li-ning-bladex-900-masters-china-2025",
    "https://liningbadminton.vn/products/khung-vot-cau-long-halbertec-motor-pro-4u-pink-p-aypv043-4",
    "https://liningbadminton.vn/products/khung-vot-cau-long-li-ning-thunder-axforce-30ex-strong-4u-p-aypv003-4",
    "https://liningbadminton.vn/products/giay-cau-long-li-ning-unisex-almighty-king-p-aytt001-6",
    "https://liningbadminton.vn/products/giay-cau-long-li-ning-feiying-nam-p-aytv029-1",
    "https://liningbadminton.vn/products/ba-lo-cau-long-li-ning-p-absu401-1",
    "https://liningbadminton.vn/products/bang-dau-chan-mo-hoi-aqar026-4"
)

$ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"

Write-Host "=== Downloading Yonex Images ==="
foreach($img in $yonexImages) {
    $out = Join-Path $dest $img.name
    if(!(Test-Path $out)) {
        try {
            Invoke-WebRequest -Uri $img.url -OutFile $out -TimeoutSec 15 -UserAgent $ua -UseBasicParsing
            Write-Host "  OK: $($img.name)"
        } catch {
            Write-Host "  FAIL: $($img.name) - $($_.Exception.Message)"
        }
    } else {
        Write-Host "  EXISTS: $($img.name)"
    }
}

Write-Host "`n=== Fetching Li-Ning Product Pages ==="
foreach($url in $liningUrls) {
    $slug = $url.Split("/")[-1]
    try {
        $response = Invoke-WebRequest -Uri $url -TimeoutSec 15 -UserAgent $ua -UseBasicParsing
        $html = $response.Content
        
        # Extract og:image
        if($html -match 'property="og:image"\s+content="([^"]+)"') {
            $imgUrl = $Matches[1]
            if($imgUrl.StartsWith("//")) { $imgUrl = "https:$imgUrl" }
            $ext = if($imgUrl -match '\.(jpg|png|webp|jpeg)') { $Matches[1] } else { "jpg" }
            $filename = "lining_${slug}.${ext}"
            $out = Join-Path $dest $filename
            if(!(Test-Path $out)) {
                Invoke-WebRequest -Uri $imgUrl -OutFile $out -TimeoutSec 15 -UserAgent $ua -UseBasicParsing
                Write-Host "  OK: $filename"
            } else {
                Write-Host "  EXISTS: $filename"
            }
        }
        
        # Extract title
        if($html -match '<title>([^|<]+)') {
            Write-Host "  Title: $($Matches[1].Trim())"
        }
        
        # Extract price
        if($html -match 'property="og:price:amount"\s+content="([^"]+)"') {
            Write-Host "  Price: $($Matches[1])"
        } elseif($html -match '"price":(\d+)') {
            Write-Host "  Price raw: $($Matches[1])"
        }
    } catch {
        Write-Host "  FAIL: $slug - $($_.Exception.Message)"
    }
    Write-Host "---"
}

Write-Host "`nDone!"
