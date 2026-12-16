@echo off
rem MCP Inspector'i baslatir (sadece yerel test icin)
rem Node, yerel https sertifikasina takilmasin diye:
set NODE_TLS_REJECT_UNAUTHORIZED=0
npx.cmd -y @modelcontextprotocol/inspector
rem Hata olursa pencere kapanmasin:
pause
