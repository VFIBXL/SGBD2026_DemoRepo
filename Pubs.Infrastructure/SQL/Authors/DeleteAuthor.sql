-- Échoue avec l'erreur 547 (FK) si l'auteur a encore des livres dans titleauthor.
DELETE FROM dbo.authors WHERE au_id = @Id;
