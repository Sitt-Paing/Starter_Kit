using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Starter_Kit.Domain.Common;

public abstract class BaseEntity<TId>
{
    [JsonPropertyOrder(-1)]
    public TId Id { get; set; } = default!;
}
