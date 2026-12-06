# tools/smoke.ps1 —— AlarmApi 冒烟测试
# 用法：
#   1) 另开一个窗口起服务：dotnet run
#   2) 在本目录执行：pwsh -File tools\smoke.ps1
# 设计说明：
#   - 全部用 Invoke-WebRequest + -SkipHttpErrorCheck，这样 4xx 不会抛异常，
#     能拿到真正的状态码去断言（Invoke-RestMethod 返回的是反序列化后的 body，
#     没有 .StatusCode 属性，用它断言状态码是拿不到的）。
#   - 任何一条不过，脚本最后退出码不为 0，方便以后接 CI。

param(
    [string]$BaseUrl = "http://localhost:5131"
)

$script:failed = 0
$script:passed = 0

function Test-Status {
    param(
        [string]$Name,
        [string]$Url,
        [int]$Expected
    )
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
    param(
        [string]$Name,
        [bool]$Condition,
        [string]$Detail = ""
    )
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

# ---------- 汇总 ----------
Write-Host ("结果：通过 {0} 条，失败 {1} 条" -f $script:passed, $script:failed) -ForegroundColor $(if ($script:failed -eq 0) { "Green" } else { "Red" })
exit $script:failed