-- Un auteur ET ses livres, en UNE requête (Dapper multi-mapping).
--   colonnes Author ...  | Id (title_id) | Name | ...
--                        ^ splitOn: "Id" = début de l'objet Title
-- LEFT JOIN : un auteur sans livre est quand même renvoyé (colonnes Title à NULL).
SELECT a.au_id          AS Id,
       a.au_lname       AS LastName,
       a.au_fname       AS FirstName,
       RTRIM(a.phone)   AS Phone,
       a.address        AS Address,
       a.city           AS City,
       a.state          AS State,
       a.zip            AS Zip,
       a.contract       AS Contract,
       t.title_id       AS Id,
       t.title          AS Name,
       RTRIM(t.type)    AS Type,
       t.price          AS Price,
       t.pubdate        AS PublishedOn
FROM dbo.authors a
LEFT JOIN dbo.titleauthor ta ON ta.au_id   = a.au_id
LEFT JOIN dbo.titles      t  ON t.title_id = ta.title_id
WHERE a.au_id = @Id
ORDER BY t.pubdate, t.title;
