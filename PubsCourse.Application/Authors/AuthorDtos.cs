using System;
using System.Collections.Generic;
using System.Text;

namespace PubsCourse.Application.Authors
{
    public record AuthorDto(
    string Id, string FullName, string Phone,
    string? Address, string? City, string? State, string? Zip, bool Contract);

}
