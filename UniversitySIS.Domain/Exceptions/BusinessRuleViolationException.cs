using System;
using System.Collections.Generic;
using System.Text;

namespace UniversitySIS.Domain.Exceptions
{
    sealed class BusinessRuleViolationException : DomainException
    {
        public BusinessRuleViolationException(string code, string message) : base(code, message)
        {
        }
    }
    
}
