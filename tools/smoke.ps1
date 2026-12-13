param(
    [string]$BaseUrl = "http://localhost:5131"
)

$script:failed = 0
$script:passed = 0

function Test-Status {
    param(
        [string]$Name, 
        [string]$Url, 
        [int]$Expected,
        [string]$Method = "Get"
    )
    try {
        $res = Invoke-WebRequest -Uri $Url -Method $Method -SkipHttpErrorCheck -TimeoutSec 10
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

# ---------- 1. 基础连通性 ----------
Write-Host "[1] 基础连通性"
Test-Status -Name "健康检查"   -Url "$BaseUrl/api/health"  -Expected 200 | Out-Null
Test-Status -Name "设备列表"   -Url "$BaseUrl/api/devices" -Expected 200 | Out-Null
Test-Status -Name "告警列表"   -Url "$BaseUrl/api/alarms"  -Expected 200 | Out-Null
Write-Host ""

# ---------- 2. 参数校验 ----------
Write-Host "[2] 参数校验应被拦成 400"
Test-Status -Name "take=0（下界）"        -Url "$BaseUrl/api/alarms?take=0"   -Expected 400 | Out-Null
Test-Status -Name "take=101（超上限）"     -Url "$BaseUrl/api/alarms?take=101" -Expected 400 | Out-Null
Test-Status -Name "deviceId=0（下界）"     -Url "$BaseUrl/api/alarms?deviceId=0" -Expected 400 | Out-Null
Write-Host ""

# ---------- 3. 上限边界与翻页 ----------
Write-Host "[3] 查询与翻页衔接"
Test-Status -Name "take=100" -Url "$BaseUrl/api/alarms?take=100" -Expected 200 | Out-Null
$page1 = Invoke-RestMethod -Uri "$BaseUrl/api/alarms?take=5"
if ($page1.data.items.Count -ge 5) {
    $lastId = $page1.data.items[-1].id
    $page2 = Invoke-RestMethod -Uri "$BaseUrl/api/alarms?take=5&beforeId=$lastId"
    $dup = @($page1.data.items.id | Where-Object { $page2.data.items.id -contains $_ })
    Test-Truth -Name "两页 id 无交集" -Condition ($dup.Count -eq 0) -Detail "重复=$($dup.Count) 条"
}
Write-Host ""

# ==========================================
# 准备阶段：创建两个专用靶子 + POST 断言
# ==========================================
# 造靶子1（给 DELETE 用）
$delIp = "10.0.1.$((Get-Random -Minimum 1 -Maximum 254))"
$delBody = @{ name = "待删除设备"; ipAddress = $delIp } | ConvertTo-Json
$delPost = Invoke-WebRequest -Uri "$BaseUrl/api/devices" -Method Post -ContentType "application/json" -Body $delBody -SkipHttpErrorCheck
$delJson = $delPost.Content | ConvertFrom-Json

Test-Truth -Name "POST 造靶子1：状态码 201" -Condition ($delPost.StatusCode -eq 201) -Detail "实际 $($delPost.StatusCode)"
Test-Truth -Name "POST 造靶子1：data.id 大于 0" -Condition ($delJson.data.id -gt 0) -Detail "id=$($delJson.data.id)"
$delId = $delJson.data.id

# 造靶子2（给 PUT 用）
$putIp = "10.0.2.$((Get-Random -Minimum 1 -Maximum 254))"
$putBody = @{ name = "待修改设备"; ipAddress = $putIp } | ConvertTo-Json
$putPost = Invoke-WebRequest -Uri "$BaseUrl/api/devices" -Method Post -ContentType "application/json" -Body $putBody -SkipHttpErrorCheck
$putJson = $putPost.Content | ConvertFrom-Json
$putId = $putJson.data.id


# ---------- 4. DELETE 测试 ----------
Write-Host "[4] DELETE 删除接口"
Test-Status -Name "DELETE 不存在的 ID" -Url "$BaseUrl/api/devices/99999" -Expected 404 -Method Delete | Out-Null
Test-Status -Name "DELETE 带告警的设备" -Url "$BaseUrl/api/devices/1" -Expected 409 -Method Delete | Out-Null

$delRes = Invoke-WebRequest -Uri "$BaseUrl/api/devices/$delId" -Method Delete -SkipHttpErrorCheck
Test-Truth -Name "DELETE 成功返回 204" -Condition ($delRes.StatusCode -eq 204) -Detail "实际 $($delRes.StatusCode)"

Test-Status -Name "删除后 GET 查不到" -Url "$BaseUrl/api/devices/$delId" -Expected 404 | Out-Null
Write-Host ""

# ---------- 5. PUT 测试 ----------
Write-Host "[5] PUT 更新接口"
# 1. 正常修改
$updateIp = "10.0.3.$((Get-Random -Minimum 1 -Maximum 254))"
$updateBody = @{ name = "改个新名字"; ipAddress = $updateIp } | ConvertTo-Json
$putRes = Invoke-WebRequest -Uri "$BaseUrl/api/devices/$putId" -Method Put -ContentType "application/json" -Body $updateBody -SkipHttpErrorCheck
Test-Truth -Name "PUT 正常修改返回 200" -Condition ($putRes.StatusCode -eq 200) -Detail "实际 $($putRes.StatusCode)"

# 2. IP 冲突
$conflictBody = @{ name = "撞车测试"; ipAddress = "192.168.1.100" } | ConvertTo-Json
$putConflict = Invoke-WebRequest -Uri "$BaseUrl/api/devices/$putId" -Method Put -ContentType "application/json" -Body $conflictBody -SkipHttpErrorCheck

# 提取返回的 JSON 内容
$conflictJson = $putConflict.Content | ConvertFrom-Json

# 👇 升级断言：既要是 409，message 里还必须包含“检查拦截”！
$isPass = ($putConflict.StatusCode -eq 409) -and ($conflictJson.message -match "检查拦截")
Test-Truth -Name "PUT IP 冲突返回 409 (且文案为应用层拦截)" -Condition $isPass -Detail "状态码=$($putConflict.StatusCode), 消息=$($conflictJson.message)"

# 3. 不存在 ID
$putNotFound = Invoke-WebRequest -Uri "$BaseUrl/api/devices/99999" -Method Put -ContentType "application/json" -Body $updateBody -SkipHttpErrorCheck
Test-Truth -Name "PUT 改不存在 ID 返回 404" -Condition ($putNotFound.StatusCode -eq 404) -Detail "实际 $($putNotFound.StatusCode)"

# 👇 4. 导师要的新断言：原样提交自己的 IP 证明 d.Id != id
# 先 GET 一下靶子，拿到它当前的真实 IP
$currentRes = Invoke-RestMethod -Uri "$BaseUrl/api/devices/$putId"
$currentIp = $currentRes.data.ipAddress

# 拿这个原样的 IP 再 PUT 回去
$sameIpBody = @{ name = "原样提交测试"; ipAddress = $currentIp } | ConvertTo-Json
$putSameRes = Invoke-WebRequest -Uri "$BaseUrl/api/devices/$putId" -Method Put -ContentType "application/json" -Body $sameIpBody -SkipHttpErrorCheck

Test-Truth -Name "PUT 原样提交自身 IP 返回 200" -Condition ($putSameRes.StatusCode -eq 200) -Detail "实际 $($putSameRes.StatusCode)"

# 5. 回收靶子
$cleanUp = Invoke-WebRequest -Uri "$BaseUrl/api/devices/$putId" -Method Delete -SkipHttpErrorCheck
Test-Truth -Name "PUT 靶子回收成功 (204)" -Condition ($cleanUp.StatusCode -eq 204) -Detail "实际 $($cleanUp.StatusCode)"
Write-Host ""

# ---------- 汇总 ----------
Write-Host ("结果：通过 {0} 条，失败 {1} 条" -f $script:passed, $script:failed) -ForegroundColor $(if ($script:failed -eq 0) { "Green" } else { "Red" })
exit $script:failed