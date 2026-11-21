/*
    Installation manuelle de la base de démonstration "pubs" (extrait).
    À utiliser UNIQUEMENT si la base pubs n'est pas installée.
    Pour la base complète : script officiel instpubs.sql (github.com/microsoft/sql-server-samples).

    Ce script n'écrit pas le schéma lui-même : il inclut (:r) les fichiers de SQL\Schema,
    les MÊMES que ceux embarqués dans Pubs.Infrastructure et utilisés par les tests.

    Exécution (mode SQLCMD) DEPUIS le dossier Pubs.Infrastructure\SQL :
        sqlcmd -S "(local)" -U sa -P "<mot de passe>" -C -i create-pubs-demo.sql
    (dans SSMS : menu Requête > Mode SQLCMD)
*/
IF DB_ID('pubs') IS NULL
    CREATE DATABASE pubs;
GO
USE pubs;
GO

-- Sécurité : si pubs est déjà installée (ex. base Microsoft complète), on ne touche à RIEN.
IF OBJECT_ID('dbo.authors') IS NOT NULL
BEGIN
    PRINT 'dbo.authors existe déjà : script ignoré, la base pubs existante est conservée.';
    SET NOEXEC ON; -- les lots suivants ne s'exécutent pas
END
GO

:r Schema\CreateTables.sql
GO
:r Schema\SeedData.sql
GO

SET NOEXEC OFF;
GO
