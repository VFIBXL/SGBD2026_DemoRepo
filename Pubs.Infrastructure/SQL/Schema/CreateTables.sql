-- Schéma pubs (extrait : authors, titles, titleauthor), contraintes comprises.
-- SOURCE UNIQUE du schéma : utilisé par les tests d'intégration (ressource embarquée)
-- et par create-pubs-demo.sql (installation manuelle avec sqlcmd).
-- Un seul lot (pas de GO) : exécutable tel quel par SqlCommand / Dapper.

CREATE TABLE dbo.authors
(
    au_id    varchar(11) NOT NULL
             CONSTRAINT UPKCL_auidind PRIMARY KEY CLUSTERED
             CHECK (au_id LIKE '[0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9][0-9][0-9]'),
    au_lname varchar(40) NOT NULL,
    au_fname varchar(20) NOT NULL,
    phone    char(12)    NOT NULL DEFAULT ('UNKNOWN'),
    address  varchar(40) NULL,
    city     varchar(20) NULL,
    state    char(2)     NULL,
    zip      char(5)     NULL CHECK (zip LIKE '[0-9][0-9][0-9][0-9][0-9]'),
    contract bit         NOT NULL
);

CREATE TABLE dbo.titles
(
    title_id varchar(6)  NOT NULL CONSTRAINT UPKCL_titleidind PRIMARY KEY CLUSTERED,
    title    varchar(80) NOT NULL,
    type     char(12)    NOT NULL DEFAULT ('UNDECIDED'),
    price    money       NULL,
    pubdate  datetime    NOT NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.titleauthor
(
    au_id      varchar(11) NOT NULL REFERENCES dbo.authors(au_id),
    title_id   varchar(6)  NOT NULL REFERENCES dbo.titles(title_id),
    au_ord     tinyint     NULL,
    royaltyper int         NULL,
    CONSTRAINT UPKCL_taind PRIMARY KEY CLUSTERED (au_id, title_id)
);
