-- 1 si l'auteur existe, 0 sinon.
SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.authors WHERE au_id = @Id) THEN 1 ELSE 0 END;
