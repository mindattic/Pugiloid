#!/usr/bin/env bash
# Runs on the box as root, from the folder deploy-server.ps1 uploaded: install.sh <host name> [port]. Safe to run again: it
# updates in place. Everything it owns is under /opt/scrapfighter, plus one systemd unit and one marked block in the Caddyfile.
set -euo pipefail
app=scrapfighter; host="${1:?host name}"; port="${2:-3061}"; home=/opt/$app
from="$(cd "$(dirname "$0")" && pwd)"

[[ "$host" =~ ^[A-Za-z0-9.-]+$ && "$port" =~ ^[0-9]+$ ]] || { echo "That isn't a host name and a port." >&2; exit 1; }
[ "$(uname -m)" = x86_64 ] || { echo "It's built for x86_64, and this is $(uname -m)." >&2; exit 1; }
if ! systemctl is-active -q $app && ss -ltnH "sport = :$port" | grep -q .; then echo "Port $port is taken by something else." >&2; exit 1; fi
mkdir -p $home
if [ "$(df --output=avail -m $home | tail -1)" -lt 500 ]; then echo "Less than 500 MB free: not installing." >&2; exit 1; fi

id -u $app &>/dev/null || useradd --system --home-dir $home --shell /usr/sbin/nologin $app

# Unpack the new copy beside the old one, then swap, so a failed upload leaves the running server alone. One old copy is kept.
rm -rf $home/next
mkdir $home/next
tar -xzf "$from/scrapfighter.tgz" -C $home/next --no-same-owner
chmod -R u=rwX,go=rX $home/next
chmod 755 $home/next/ScrapFighter.Server
if ldd $home/next/ScrapFighter.Server | grep "not found"; then echo "A library it needs is missing." >&2; rm -rf $home/next; exit 1; fi
rm -rf $home/previous
[ ! -d $home/app ] || mv $home/app $home/previous
mv $home/next $home/app

cat > /etc/systemd/system/$app.service <<UNIT
[Unit]
Description=Scrap Fighter room server
After=network.target

[Service]
User=$app
WorkingDirectory=$home/app
ExecStart=$home/app/ScrapFighter.Server
Environment=HOST=127.0.0.1 PORT=$port DOTNET_EnableDiagnostics=0
Restart=on-failure
RestartSec=3
MemoryMax=300M
CPUQuota=100%
NoNewPrivileges=yes
ProtectSystem=strict
ProtectHome=yes
PrivateTmp=yes

[Install]
WantedBy=multi-user.target
UNIT

healthy() {
  for _ in $(seq 20); do
    if curl -fs -m 2 "http://127.0.0.1:$port/healthz"; then echo; return 0; fi
    sleep 0.5
  done
  return 1
}
systemctl daemon-reload
systemctl enable -q $app
systemctl restart $app || true
if ! healthy; then
  journalctl -u $app --no-pager -n 30 >&2
  systemctl stop $app || true
  if [ -d $home/previous ]; then
    rm -rf $home/app
    mv $home/previous $home/app
    systemctl restart $app
    echo "The new one didn't start; the old one is back." >&2
  fi
  exit 1
fi

# Other sites share this Caddyfile: keep a copy, and put it back if ours does not validate.
if ! grep -qF "$host {" /etc/caddy/Caddyfile; then
  cp -p /etc/caddy/Caddyfile /etc/caddy/Caddyfile.before-$app
  printf '\n# %s\n%s {\n\treverse_proxy 127.0.0.1:%s\n}\n' "$app" "$host" "$port" >> /etc/caddy/Caddyfile
  if ! caddy validate --config /etc/caddy/Caddyfile >/dev/null 2>&1; then
    cp -p /etc/caddy/Caddyfile.before-$app /etc/caddy/Caddyfile
    echo "The Caddyfile did not validate with our block; put back as it was." >&2
    exit 1
  fi
  systemctl reload caddy
fi
echo "Running at https://$host"
