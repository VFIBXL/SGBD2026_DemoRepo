using Moq;
using PubsCourse.Application.Authors;
using PubsCourse.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace PubsCourse.Tests.Application.Authors
{
    public class GetAllAuthorsUseCaseTests
    {
        private readonly Mock<IAuthorRepository> _repo = new();

        private const string WhiteId = "172-32-1176";
        private const string GreenId = "213-46-8915";

        public static Author White() =>
            Author.Create(WhiteId, "White", "Johnson", "408 496-7223", "10932 Bigge Rd.", "Menlo Park", "CA", "94025", true);

        public static Author Green() =>
            Author.Create(GreenId, "Green", "Marjorie", "415 986-7020", "309 63rd St. #411", "Oakland", "CA", "94618", true);

        [Fact]
        public async Task GetAll_with_no_author_returns_empty_list()
        {
            _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

            Assert.Empty(await new GetAllAuthorsUseCase(_repo.Object).ExecuteAsync());
        }

        [Fact]
        public async Task GetAll_returns_every_author_as_dto()
        {
            _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
                 .ReturnsAsync([Green(), White()]);

            var dtos = await new GetAllAuthorsUseCase(_repo.Object).ExecuteAsync();

            Assert.Equal(["Marjorie Green", "Johnson White"], dtos.Select(d => d.FullName));
        }
    }
}
