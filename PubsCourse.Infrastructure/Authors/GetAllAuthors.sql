-- Tous les auteurs, triés par nom.
-- Les alias (au_lname AS LastName) font le mapping colonne -> propriété pour Dapper.
SELECT au_id        AS Id,
       au_lname     AS LastName,
       au_fname     AS FirstName,
       RTRIM(phone) AS Phone,   -- char(12) : 'UNKNOWN' revient complété d'espaces sans RTRIM
       address      AS Address,
       city         AS City,
       state        AS State,
       zip          AS Zip,
       contract     AS Contract
FROM dbo.authors
ORDER BY au_lname, au_fname;
