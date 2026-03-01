-- =================================================================
-- PiAxis – Row Level Security Policies
-- Database: Piaxis_local (PostgreSQL)
-- Run this entire file in pgAdmin Query Tool or psql
-- =================================================================


-- -----------------------------------------------------------------
-- STEP 1: Create Tables
-- -----------------------------------------------------------------

CREATE TABLE IF NOT EXISTS users (
    id    SERIAL PRIMARY KEY,
    email VARCHAR(255),
    role  VARCHAR(50)  -- values: 'admin', 'architect'
);

-- Add source and owner_id columns to existing details table
ALTER TABLE details ADD COLUMN IF NOT EXISTS source   VARCHAR(50) DEFAULT 'standard';
ALTER TABLE details ADD COLUMN IF NOT EXISTS owner_id INTEGER REFERENCES users(id);


-- -----------------------------------------------------------------
-- STEP 2: Seed Users
-- -----------------------------------------------------------------

INSERT INTO users (id, email, role) VALUES
(1, 'admin@piaxis.com',     'admin'),
(2, 'architect@piaxis.com', 'architect')
ON CONFLICT (id) DO NOTHING;


-- -----------------------------------------------------------------
-- STEP 3: Update Details Source Values
-- -----------------------------------------------------------------

UPDATE details SET source = 'standard'                   WHERE id = 1;
UPDATE details SET source = 'standard'                   WHERE id = 2;
UPDATE details SET source = 'user_project', owner_id = 2 WHERE id = 3;


-- -----------------------------------------------------------------
-- STEP 4: Create Non-Superuser Role for RLS Connection
-- (Superusers bypass RLS — a separate role is required)
-- -----------------------------------------------------------------

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'piaxis_user') THEN
        CREATE ROLE piaxis_user WITH LOGIN PASSWORD 'piaxis123';
    END IF;
END
$$;

GRANT CONNECT  ON DATABASE "Piaxis_local"  TO piaxis_user;
GRANT USAGE    ON SCHEMA public            TO piaxis_user;
GRANT SELECT   ON details                  TO piaxis_user;
GRANT SELECT   ON users                    TO piaxis_user;
GRANT SELECT   ON detail_usage_rules       TO piaxis_user;


-- -----------------------------------------------------------------
-- STEP 5: Enable and Force Row Level Security
-- FORCE ensures RLS applies even to table owners / superusers
-- -----------------------------------------------------------------

ALTER TABLE details ENABLE ROW LEVEL SECURITY;
ALTER TABLE details FORCE  ROW LEVEL SECURITY;


-- -----------------------------------------------------------------
-- STEP 6: Drop Existing Policies (safe re-run)
-- -----------------------------------------------------------------

DROP POLICY IF EXISTS admin_all_access             ON details;
DROP POLICY IF EXISTS architect_standard_access    ON details;
DROP POLICY IF EXISTS architect_own_project_access ON details;


-- -----------------------------------------------------------------
-- STEP 7: Create RLS Policies
-- -----------------------------------------------------------------

-- Policy 1: Admin sees ALL rows regardless of source
-- Condition: session variable app.user_role must equal 'admin'
CREATE POLICY admin_all_access
    ON details
    FOR SELECT
    USING (
        current_setting('app.user_role', true) = 'admin'
    );


-- Policy 2: Architect sees details where source = 'standard'
-- Condition: session role is 'architect' AND source is 'standard'
CREATE POLICY architect_standard_access
    ON details
    FOR SELECT
    USING (
        current_setting('app.user_role', true) = 'architect'
        AND source = 'standard'
    );


-- Policy 3: Architect sees their OWN user_project details
-- Condition: session role is 'architect' AND source is 'user_project'
--            AND owner_id matches the session user id
CREATE POLICY architect_own_project_access
    ON details
    FOR SELECT
    USING (
        current_setting('app.user_role', true) = 'architect'
        AND source = 'user_project'
        AND owner_id = current_setting('app.user_id', true)::integer
    );


-- -----------------------------------------------------------------
-- STEP 8: Verify Everything
-- -----------------------------------------------------------------

-- Check RLS is enabled and forced
SELECT
    relname,
    relrowsecurity       AS rls_enabled,
    relforcerowsecurity  AS rls_forced
FROM pg_class
WHERE relname = 'details';
-- Expected: rls_enabled = true, rls_forced = true


-- Check all 3 policies exist
SELECT policyname, cmd, qual
FROM pg_policies
WHERE tablename = 'details';
-- Expected: 3 rows listed


-- Check details data is correct
SELECT id, title, source, owner_id FROM details;
-- Expected:
-- 1 | External Wall – Slab Junction... | standard     | null
-- 2 | Window Sill Detail with Drip     | standard     | null
-- 3 | Internal Wall – Floor Junction   | user_project | 2


-- -----------------------------------------------------------------
-- STEP 9: Manual RLS Test in pgAdmin
-- Simulate different users to verify policies work
-- -----------------------------------------------------------------

-- Test 1: Admin should see all 3 rows
SET app.user_role = 'admin';
SET app.user_id   = '1';
SELECT id, title, source FROM details;
-- Expected: 3 rows


-- Test 2: Architect (User 2 — owns detail 3) should see 3 rows
SET app.user_role = 'architect';
SET app.user_id   = '2';
SELECT id, title, source FROM details;
-- Expected: 3 rows (2 standard + 1 user_project they own)


-- Test 3: Architect (User 99 — owns nothing) should see 2 rows
SET app.user_role = 'architect';
SET app.user_id   = '99';
SELECT id, title, source FROM details;
-- Expected: 2 rows (standard only)


-- =================================================================
-- POLICY SUMMARY
-- =================================================================
--
-- | Policy                       | Role      | Condition                          |
-- |------------------------------|-----------|------------------------------------|
-- | admin_all_access             | admin     | No restrictions — sees all rows    |
-- | architect_standard_access    | architect | source = 'standard'                |
-- | architect_own_project_access | architect | source = 'user_project'            |
-- |                              |           | AND owner_id matches session user  |
--
-- Access Matrix:
-- | Detail | Source       | Admin | Architect(User 2) | Architect(User 99) |
-- |--------|-------------|-------|-------------------|--------------------|
-- | 1      | standard     |  YES  |        YES        |        YES         |
-- | 2      | standard     |  YES  |        YES        |        YES         |
-- | 3      | user_project |  YES  |   YES (owner)     |    NO (not owner)  |
--
-- =================================================================
