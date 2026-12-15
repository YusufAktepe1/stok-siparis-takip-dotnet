/* ============================================================
   00 - Veritabanını oluşturur (yoksa)
   ============================================================ */
IF DB_ID(N'StokSiparisDb') IS NULL
    CREATE DATABASE StokSiparisDb;
GO
