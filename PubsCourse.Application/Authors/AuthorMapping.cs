using PubsCourse.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace PubsCourse.Application.Authors
{
    public static class AuthorMapping
    {
        public static AuthorDto ToDto(this Author a) =>
            new(a.Id, $"{a.FirstName} {a.LastName}", a.Phone, a.Address, a.City, a.State, a.Zip, a.Contract);
    }
}
