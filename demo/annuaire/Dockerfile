# Demonstration Samba AD domain controller: a real Active Directory directory
# (AD schema, sAMAccountName, memberOf) to try S-Aloha without an organisation's
# information system. Never in production: the existing AD is connected instead.
FROM docker.io/library/debian:bookworm-slim
RUN apt-get update \
 && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
      samba samba-ad-dc samba-ad-provision winbind krb5-user ldb-tools \
 && rm -rf /var/lib/apt/lists/* /etc/samba/smb.conf
COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh
EXPOSE 389
ENTRYPOINT ["/entrypoint.sh"]
