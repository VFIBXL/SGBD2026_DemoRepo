-- Données de démonstration reprises de la base exemple Microsoft pubs (extrait).
-- Utilisé par les tests d'intégration et par create-pubs-demo.sql.
--
-- Cas utiles pour les tests :
--   213-46-8915 Green    : 2 livres (BU1032, BU2075)
--   409-56-7008 Bennet   : 1 livre  (BU1032, co-écrit avec Green)
--   172-32-1176 White    : AUCUN livre (supprimable)
--   341-22-1782 Smith    : AUCUN livre, contract = 0

INSERT INTO dbo.authors (au_id, au_lname, au_fname, phone, address, city, state, zip, contract) VALUES
('172-32-1176', 'White',    'Johnson',  '408 496-7223', '10932 Bigge Rd.',      'Menlo Park', 'CA', '94025', 1),
('213-46-8915', 'Green',    'Marjorie', '415 986-7020', '309 63rd St. #411',    'Oakland',    'CA', '94618', 1),
('238-95-7766', 'Carson',   'Cheryl',   '415 548-7723', '589 Darwin Ln.',       'Berkeley',   'CA', '94705', 1),
('267-41-2394', 'O''Leary', 'Michael',  '408 286-2428', '22 Cleveland Av. #14', 'San Jose',   'CA', '95128', 1),
('274-80-9391', 'Straight', 'Dean',     '415 834-2919', '5420 College Av.',     'Oakland',    'CA', '94609', 1),
('341-22-1782', 'Smith',    'Meander',  '913 843-0462', '10 Mississippi Dr.',   'Lawrence',   'KS', '66044', 0),
('409-56-7008', 'Bennet',   'Abraham',  '415 658-9932', '6223 Bateman St.',     'Berkeley',   'CA', '94705', 1),
('427-17-2319', 'Dull',     'Ann',      '415 836-7128', '3410 Blonde St.',      'Palo Alto',  'CA', '94301', 1);

INSERT INTO dbo.titles (title_id, title, type, price, pubdate) VALUES
('BU1032', 'The Busy Executive''s Database Guide', 'business', 19.99, '1991-06-12'),
('BU2075', 'You Can Combat Computer Stress!',       'business',  2.99, '1991-06-30'),
('BU1111', 'Cooking with Computers: Surreptitious Balance Sheets', 'business', 11.95, '1991-06-09'),
('PC1035', 'But Is It User Friendly?',              'popular_comp', 22.95, '1991-06-30');

INSERT INTO dbo.titleauthor (au_id, title_id, au_ord, royaltyper) VALUES
('409-56-7008', 'BU1032', 1, 60),
('213-46-8915', 'BU1032', 2, 40),
('213-46-8915', 'BU2075', 1, 100),
('267-41-2394', 'BU1111', 2, 40),
('238-95-7766', 'PC1035', 1, 100);
