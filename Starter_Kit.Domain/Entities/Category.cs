using Starter_Kit.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Starter_Kit.Domain.Entities;

public class Category : BaseAuditableEntity<int>
{
    public string Name { get; set; } = string.Empty!;

    public string Description { get; set; } = string.Empty!;
}
