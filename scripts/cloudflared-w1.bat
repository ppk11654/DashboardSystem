@echo off
:: 進入程式所在目錄 
cd /d "D:\GreenTools\Cloudflared\"

:: 執行隧道，並明確指定 config 檔案路徑(原預設 C:\Users\ppk11\.cloudflared\config.yml)
D:\GreenTools\Cloudflared\cloudflared-windows-amd64.exe tunnel --token eyJhIjoiMzI3ZGRkMTBlZWJhNjI3YjE3YjFjZWU1NmMzMzRmYjEiLCJ0IjoiMmRhODFlNzYtZTE2OS00OWUyLTljZjUtOGQwNTFlZGI4NWE2IiwicyI6IlpHVTFOelV3TVdRdFpUTXdNeTAwWkdabExUbGpOMk10TW1FelpUTTJaVGd6WmpNMiJ9 --config "D:\GreenTools\Cloudflared\cloudflared-w1.yml" run myproject > "D:\GreenTools\Cloudflared\tunnel_log.txt" 2>&1