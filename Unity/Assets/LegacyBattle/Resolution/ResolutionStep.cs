using System;

namespace YuanQi.Battle.Resolution
{
    public sealed class ResolutionStep
    {
        public ResolutionStep(string code, string message)
        {
            Code = code ?? throw new ArgumentNullException(nameof(code));
            Message = message ?? throw new ArgumentNullException(nameof(message));
        }

        public string Code { get; }
        public string Message { get; }

        public override string ToString() => Message;
    }
}
