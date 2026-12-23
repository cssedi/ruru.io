#!/bin/bash
# Runs once, when the server is created. Terraform fills in the disk's id.
set -euxo pipefail

# 1 GB of memory is tight, so give it room to breathe.
dd if=/dev/zero of=/swapfile bs=1M count=1024
chmod 600 /swapfile
mkswap /swapfile
swapon /swapfile
echo '/swapfile none swap defaults 0 0' >> /etc/fstab

# The data disk is attached just after the server starts. It's only formatted if it's empty.
disk=/dev/disk/by-id/nvme-Amazon_Elastic_Block_Store_${volume_id}
for _ in $(seq 60); do [ -e "$disk" ] && break; sleep 5; done
[ -n "$(lsblk --noheadings --output FSTYPE "$(readlink -f "$disk")")" ] || mkfs.xfs "$disk"
mkdir -p /data
echo "$disk /data xfs defaults,nofail 0 2" >> /etc/fstab
mount /data

dnf install -y docker
mkdir -p /usr/libexec/docker/cli-plugins
curl --fail --silent --show-error --location --output /usr/libexec/docker/cli-plugins/docker-compose \
  https://github.com/docker/compose/releases/download/v2.40.3/docker-compose-linux-aarch64
echo 'd26373b19e89160546d15407516cc59f453030d9bc5b43ba7faf16f7b4980137  /usr/libexec/docker/cli-plugins/docker-compose' | sha256sum --check
chmod +x /usr/libexec/docker/cli-plugins/docker-compose

# After a restart, wait for the data disk so the database can't start on the wrong one.
mkdir -p /etc/systemd/system/docker.service.d
printf '[Unit]\nRequiresMountsFor=/data\n' > /etc/systemd/system/docker.service.d/data-disk.conf
systemctl daemon-reload
systemctl enable --now docker

mkdir -p /opt/ruru
cat > /etc/systemd/system/ruru-backup.service <<'EOF'
[Unit]
Description=Back up the ruru database to S3
ConditionPathExists=/opt/ruru/current-version

[Service]
Type=oneshot
ExecStart=/opt/ruru/backup.sh
EOF
cat > /etc/systemd/system/ruru-backup.timer <<'EOF'
[Unit]
Description=Back up ruru every night at 02:00 South African time

[Timer]
OnCalendar=*-*-* 00:00:00 UTC
Persistent=true

[Install]
WantedBy=timers.target
EOF
systemctl enable --now ruru-backup.timer
