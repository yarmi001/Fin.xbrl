using System;
using System.Runtime.Serialization;

namespace Fin.Core.Common
{
    [Serializable]
    public class DomainException : Exception
    {
        public string Code { get; }

        public DomainException(string code, string message) : base(message)
        {
            Code = code;
        }

        public DomainException(string code, string message, Exception inner) : base(message, inner)
        {
            Code = code;
        }

        protected DomainException(SerializationInfo info, StreamingContext context) : base(info, context)
        {
            Code = info.GetString("Code");
        }

        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue("Code", Code);
        }
    }

    [Serializable]
    public sealed class ValidationException : DomainException
    {
        public ValidationException(string message) : base("VALIDATION", message) { }
        public ValidationException(string message, Exception inner) : base("VALIDATION", message, inner) { }
        private ValidationException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public sealed class XbrlException : DomainException
    {
        public XbrlException(string message) : base("XBRL", message) { }
        public XbrlException(string message, Exception inner) : base("XBRL", message, inner) { }
        private XbrlException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public sealed class BuildException : DomainException
    {
        public BuildException(string message) : base("BUILD", message) { }
        public BuildException(string message, Exception inner) : base("BUILD", message, inner) { }
        private BuildException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }
}
