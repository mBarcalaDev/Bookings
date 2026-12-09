param(
    [string]$BaseUrl = "http://localhost:5128/api"
)

$ErrorActionPreference = "Stop"
$BaseUrl = $BaseUrl.TrimEnd("/")

$suffix = [Guid]::NewGuid().ToString("N").Substring(0, 6)

$roomA = "Seed-Room-A-$suffix"
$roomB = "Seed-Room-B-$suffix"

$start = [DateTimeOffset]::new(
    [DateTime]::UtcNow.Date.AddDays(1).AddHours(10),
    [TimeSpan]::Zero
)

function New-SeedBooking {
    param(
        [string]$ResourceId,
        [string]$Name,
        [string]$Email,
        [DateTimeOffset]$Start,
        [DateTimeOffset]$End
    )

    $body = @{
        resourceId = $ResourceId
        customer = @{
            name = $Name
            email = $Email
        }
        start = $Start.ToString("o")
        end = $End.ToString("o")
    } | ConvertTo-Json -Depth 4

    Invoke-RestMethod `
        -Uri "$BaseUrl/bookings" `
        -Method Post `
        -ContentType "application/json" `
        -Body $body
}

$first = New-SeedBooking `
    -ResourceId $roomA `
    -Name "Martin" `
    -Email "martin@example.com" `
    -Start $start `
    -End ($start.AddHours(2))

$second = New-SeedBooking `
    -ResourceId $roomA `
    -Name "Ana" `
    -Email "ana@example.com" `
    -Start ($start.AddHours(1)) `
    -End ($start.AddHours(3))

$third = New-SeedBooking `
    -ResourceId $roomA `
    -Name "Luis" `
    -Email "luis@example.com" `
    -Start ($start.AddHours(2)) `
    -End ($start.AddHours(4))

$fourth = New-SeedBooking `
    -ResourceId $roomB `
    -Name "Pedro" `
    -Email "pedro@example.com" `
    -Start $start `
    -End ($start.AddHours(2))

Invoke-RestMethod `
    -Uri "$BaseUrl/bookings/$($first.id)/confirm" `
    -Method Post | Out-Null

Invoke-RestMethod `
    -Uri "$BaseUrl/bookings/$($third.id)/confirm" `
    -Method Post | Out-Null

Invoke-RestMethod `
    -Uri "$BaseUrl/bookings/$($fourth.id)/cancel" `
    -Method Post `
    -ContentType "application/json" `
    -Body '{"reason":"Seed data cancellation"}' | Out-Null

Write-Host "Seed data created successfully."
Write-Host "Resources: $roomA, $roomB"
Write-Host "Confirmed: $($first.id)"
Write-Host "Pending:   $($second.id)"
Write-Host "Confirmed: $($third.id)"
Write-Host "Cancelled: $($fourth.id)"