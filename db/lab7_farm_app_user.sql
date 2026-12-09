-- 中文说明：创建 MySQL 账号 farm_app，只授予业务库的增删改查权限（不含 DDL）。
-- ============================================================
-- Лабораторная работа 7. Служебный пользователь MySQL для приложения
-- Выполнять от root.
-- ============================================================
CREATE USER IF NOT EXISTS 'farm_app'@'localhost'
  IDENTIFIED BY 'FarmApp_2026!';

GRANT SELECT, INSERT, UPDATE, DELETE
  ON farm_enterprise.* TO 'farm_app'@'localhost';

FLUSH PRIVILEGES;

