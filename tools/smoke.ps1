param(
    [string]$BaseUrl = "http://localhost:5131"
)

$script:failed = 0
$script:passed = 0

function Test-Status {
    param([string]$Name, [string]$Url, [int]$Expected)
    try {
        $res = Invoke-WebRequest -Uri $Url -SkipHttpErrorCheck -TimeoutSec 10
    }
    catch {
        Write-Host "  FAIL  $Name  请求失败：$($_.Exception.Message)" -ForegroundColor Red
        $script:failed++
        return $null
    }

    if ([int]$res.StatusCode -eq $Expected) {
        Write-Host "  PASS  $Name  (HTTP $Expected)" -ForegroundColor Green
        $script:passed++
    }
    else {
        Write-Host "  FAIL  $Name  期望 $Expected，实际 $($res.StatusCode)" -ForegroundColor Red
        $script:failed++
    }
    return $res
}

function Test-Truth {
    param([string]$Name, [bool]$Condition, [string]$Detail = "")
    if ($Condition) {
        Write-Host "  PASS  $Name  $Detail" -ForegroundColor Green
        $script:passed++
    }
    else {
        Write-Host "  FAIL  $Name  $Detail" -ForegroundColor Red
        $script:failed++
    }
}

Write-Host "开始冒烟测试：$BaseUrl" -ForegroundColor Cyan
Write-Host ""

# ---------- 1. 基础连通性（预期 200） ----------
Write-Host "[1] 基础连通性"
Test-Status -Name "健康检查"   -Url "$BaseUrl/api/health"  -Expected 200 | Out-Null
Test-Status -Name "设备列表"   -Url "$BaseUrl/api/devices" -Expected 200 | Out-Null
Test-Status -Name "告警列表"   -Url "$BaseUrl/api/alarms"  -Expected 200 | Out-Null
Write-Host ""

# ---------- 2. 参数校验（预期 400） ----------
Write-Host "[2] 参数校验应被拦成 400"
$r = Test-Status -Name "take=0（下界）"        -Url "$BaseUrl/api/alarms?take=0"   -Expected 400
if ($r) {
    $body = $r.Content | ConvertFrom-Json
    Test-Truth -Name "take=0 返回统一错误体" -Condition ($body.code -eq 400 -and $body.data -eq $null) -Detail "code=$($body.code)"
}
Test-Status -Name "take=101（超上限）"     -Url "$BaseUrl/api/alarms?take=101" -Expected 400 | Out-Null
Test-Status -Name "take=105（超上限）"     -Url "$BaseUrl/api/alarms?take=105" -Expected 400 | Out-Null
Test-Status -Name "deviceId=0（下界）"     -Url "$BaseUrl/api/alarms?deviceId=0" -Expected 400 | Out-Null
Write-Host ""

# ---------- 3. 上限边界（预期 200） ----------
Write-Host "[3] take=100 是合法上限"
$r100 = Test-Status -Name "take=100" -Url "$BaseUrl/api/alarms?take=100" -Expected 200
if ($r100) {
    $d = ($r100.Content | ConvertFrom-Json).data
    Test-Truth -Name "返回条数不超过 100" -Condition ($d.items.Count -le 100) -Detail "items=$($d.items.Count)"
    Test-Truth -Name "字段投影正确" -Condition ($null -ne $d.items[0].id -and $null -ne $d.items[0].deviceId -and $null -ne $d.items[0].message -and $null -ne $d.items[0].createdAt) -Detail "id/deviceId/message/createdAt"
}
Write-Host ""

# ---------- 4. 翻页衔接（不重不漏） ----------
Write-Host "[4] keyset 翻页不重不漏"
$page1 = Invoke-RestMethod -Uri "$BaseUrl/api/alarms?take=5"
if ($page1.data.items.Count -lt 5) {
    Write-Host "  SKIP  库里的数据不足两页，跳过翻页断言（当前总条数偏少）" -ForegroundColor Yellow
}
else {
    $lastId = $page1.data.items[-1].id
    $page2 = Invoke-RestMethod -Uri "$BaseUrl/api/alarms?take=5&beforeId=$lastId"

    $ids1 = @($page1.data.items.id)
    $ids2 = @($page2.data.items.id)
    $dup = @($ids1 | Where-Object { $ids2 -contains $_ })

    Test-Truth -Name "第二页首条 id 小于第一页末条" -Condition ($page2.data.items[0].id -lt $lastId) -Detail "page1 末=$lastId, page2 首=$($page2.data.items[0].id)"
    Test-Truth -Name "两页 id 无交集" -Condition ($dup.Count -eq 0) -Detail "重复=$($dup.Count) 条"
}
Write-Host ""

# ---------- 5. POST 新增与详情回查 ----------
# 📌 预测（第三次牢记）：
# 1. POST 状态码为 201。
# 2. POST 返回的 JSON 中，data.id 应大于 0。
# 3. 拿着返回的 id 进行 GET 请求，状态码为 200，且 name 和刚传的一致。
Write-Host "[5] POST 新增与详情回查"
$randomSuffix = Get-Random -Minimum 1 -Maximum 254
$testIp = "10.0.0.$randomSuffix"

$body = @{
    name = "监听器具"
    ipAddress = $testIp
} | ConvertTo-Json

$resPost = Invoke-WebRequest -Uri "$BaseUrl/api/devices" -Method Post -ContentType "application/json" -Body $body -SkipHttpErrorCheck

# 断言 1：POST 状态码 201
if ($resPost.StatusCode -eq 201) {
    Write-Host "  PASS  POST 测试：状态码 201" -ForegroundColor Green
    $script:passed++
} else {
    Write-Host "  FAIL  POST 测试：状态码不对，实际是 $($resPost.StatusCode)" -ForegroundColor Red
    $script:failed++
}

$jsonData = $resPost.Content | ConvertFrom-Json
$newId = $jsonData.data.id

# 断言 2：直接挂在 POST 返回的 data.id 上（导师要求的补全）
Test-Truth -Name "POST 返回的 data.id 大于 0" -Condition ($null -ne $newId -and $newId -gt 0) -Detail "id=$newId"

# 断言 3 & 4：GET 查详情
$resid = Invoke-RestMethod -Uri "$BaseUrl/api/devices/$newId" -Method Get -SkipHttpErrorCheck
Test-Truth -Name "GET 查详情：名字正确" -Condition ($resid.data.name -eq "监听器具") -Detail "name=$($resid.data.name)"
Test-Truth -Name "GET 查详情：ID 大于 0" -Condition ($resid.data.id -gt 0) -Detail "id=$($resid.data.id)"

Write-Host ""

# ---------- 汇总 ----------
Write-Host ("结果：通过 {0} 条，失败 {1} 条" -f $script:passed, $script:failed) -ForegroundColor $(if ($script:failed -eq 0) { "Green" } else { "Red" })
exit $script:failed