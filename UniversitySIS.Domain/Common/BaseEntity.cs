using System;
using System.Collections.Generic;
using System.Text;

namespace UniversitySIS.Domain.Common
{
    public abstract class BaseEntity
    {
        public long Id { get; protected set; }
    }
}
