using System;
using System.Collections.Generic;
using System.Text;

namespace Starter_Kit.Domain.Common;

public abstract class BaseEntity<TId>
{
    public TId Id { get; set; } = default!;
}
