using System;
using System.Collections.Generic;
using System.Text;

namespace Starter_Kit.Domain.Common;

public class PageResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalRecords { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
}
