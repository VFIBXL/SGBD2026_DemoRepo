using PubsCourse.Application.Authors;
using PubsCourse.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace PubsCourse.Tests.Application.Authors
{
    public class AuthorMappingTests
    {
        private const string WhiteId = "172-32-1176";
        public static Author White() =>
            Author.Create(WhiteId, "White", "Johnson", "408 496-7223", "10932 Bigge Rd.", "Menlo Park", "CA", "94025", true);

        [Fact]
        public void ToDto_copies_fields_and_builds_full_name()
        {
            var dto = White().ToDto();

            Assert.Equal(White().Id, dto.Id);
            Assert.Equal(White().Phone, dto.Phone);
            Assert.Equal(White().Address, dto.Address);
            Assert.Equal(White().City, dto.City);
            Assert.Equal(White().State, dto.State);
            Assert.Equal(White().Zip, dto.Zip);
            Assert.Equal(White().Contract, dto.Contract);
            Assert.Equal($"{White().FirstName} {White().LastName}", dto.FullName);
        }
    }
}
