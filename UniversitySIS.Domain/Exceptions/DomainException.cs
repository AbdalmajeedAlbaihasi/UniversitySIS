using System;
using System.Collections.Generic;
using System.Text;

namespace UniversitySIS.Domain.Exceptions
{
    public abstract class DomainException : Exception
    {
        public string Code { get; private set; }
        protected DomainException(string code, string message) : base(message)
        {
            Code = code;
        }
    }
}
