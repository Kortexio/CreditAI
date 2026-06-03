-- RLS por tenant_id (PostgreSQL) — aplicar em producao apos validacao
-- Requer: ALTER TABLE credit_requests ENABLE ROW LEVEL SECURITY;

CREATE OR REPLACE FUNCTION creditai_current_tenant_id()
RETURNS uuid AS $$
BEGIN
  RETURN NULLIF(current_setting('app.tenant_id', true), '')::uuid;
EXCEPTION
  WHEN others THEN
    RETURN NULL;
END;
$$ LANGUAGE plpgsql STABLE;

-- Exemplo de politica (desativada por defeito no EF; ativar quando app seta app.tenant_id por sessao):
-- CREATE POLICY credit_requests_tenant_isolation ON credit_requests
--   USING ("TenantId" = creditai_current_tenant_id());
