-- Les paramètres @Xxx sont lus sur l'objet Author passé à Dapper (@Id <- author.Id, ...).
INSERT INTO dbo.authors (au_id, au_lname, au_fname, phone, address, city, state, zip, contract)
VALUES (@Id, @LastName, @FirstName, @Phone, @Address, @City, @State, @Zip, @Contract);
