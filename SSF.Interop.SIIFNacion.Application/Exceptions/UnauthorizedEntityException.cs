using System;
using System.Runtime.Serialization;

namespace SSF.Interop.SIIFNacion.Application.Exceptions
{
    public class UnauthorizedEntityException : ApplicationException
    {
        public UnauthorizedEntityException(string message) : base(message)
        {
        }

        public UnauthorizedEntityException(string message, Exception innerException) : base(message, innerException)
        {
        }

        protected UnauthorizedEntityException(SerializationInfo info, StreamingContext context) : base(info, context)
        {
        }
    }
}
