# Script para criar pedido de crédito de teste via API do CreditAI

$apiUrl = "http://localhost:5248/api/credit-requests"

$body = @{
    subjectName = "Empresa Teste Lda"
    subjectTaxId = "503123456"
    subjectType = "Company"
    segment = "Sme"
    applicantMarket = "Portugal"
    amountRequested = 100000
    termMonths = 36
    purpose = "Equipamento informático - teste sistema"
    collateralDescription = "Equipamento adquirido"
} | ConvertTo-Json

Write-Host "Criando pedido de crédito de teste..." -ForegroundColor Cyan
Write-Host "URL: $apiUrl" -ForegroundColor Gray
Write-Host ""

try {
    # Como a API está em Development mode, vamos tentar sem autenticação
    $response = Invoke-WebRequest -Uri $apiUrl -Method POST `
        -Body $body `
        -ContentType "application/json" `
        -UseBasicParsing
    
    $result = $response.Content | ConvertFrom-Json
    
    Write-Host "✅ Pedido criado com sucesso!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Request ID: $($result.id)" -ForegroundColor Yellow
    Write-Host "Status: $($result.status)" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Acesse a aplicação Web para ver:" -ForegroundColor Cyan
    Write-Host "  • Dashboard: http://localhost:5188" -ForegroundColor White
    Write-Host "  • Pedidos: http://localhost:5188/requests" -ForegroundColor White
    Write-Host "  • Dados Manuais: http://localhost:5188/manual-data" -ForegroundColor White
    
} catch {
    Write-Host "❌ Erro ao criar pedido:" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host ""
    Write-Host "Motivo: A API requer autenticação em modo Development" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "📝 Alternativa: Criar pedido pela interface Web" -ForegroundColor Cyan
    Write-Host "   1. Acesse: http://localhost:5188" -ForegroundColor White
    Write-Host "   2. Login: admin@creditai.local / ChangeMe@1234" -ForegroundColor White
    Write-Host "   3. Clique em 'Pedidos' ou 'Novo Pedido'" -ForegroundColor White
    Write-Host "   4. Preencha o formulário" -ForegroundColor White
    Write-Host "   5. Submeta" -ForegroundColor White
    Write-Host ""
    Write-Host "   Após submissão, o pipeline vai processar e criar" -ForegroundColor White
    Write-Host "   dados manuais pendentes se necessário." -ForegroundColor White
}
