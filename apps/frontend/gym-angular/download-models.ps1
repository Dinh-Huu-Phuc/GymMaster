# Download Face API Models
Write-Host "📥 Downloading Face API models..." -ForegroundColor Green

# Create models directory
$modelsDir = "src/assets/models"
if (!(Test-Path $modelsDir)) {
    New-Item -ItemType Directory -Path $modelsDir -Force | Out-Null
}

# Base URL
$baseUrl = "https://raw.githubusercontent.com/justadudewhohacks/face-api.js/master/weights"

# Model files to download
$models = @(
    "tiny_face_detector_model-weights_manifest.json",
    "tiny_face_detector_model-shard1",
    "face_landmark_68_model-weights_manifest.json",
    "face_landmark_68_model-shard1",
    "face_recognition_model-weights_manifest.json",
    "face_recognition_model-shard1",
    "face_recognition_model-shard2"
)

foreach ($model in $models) {
    $url = "$baseUrl/$model"
    $output = "$modelsDir/$model"
    
    Write-Host "  Downloading $model..." -ForegroundColor Cyan
    try {
        Invoke-WebRequest -Uri $url -OutFile $output -ErrorAction Stop
        Write-Host "  ✅ Downloaded $model" -ForegroundColor Green
    } catch {
        Write-Host "  ❌ Failed to download $model" -ForegroundColor Red
        Write-Host "  Error: $_" -ForegroundColor Red
    }
}

Write-Host "`n✅ Model download complete!" -ForegroundColor Green
Write-Host "Models saved to: $modelsDir" -ForegroundColor Yellow
