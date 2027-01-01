// Result of a rule: a value on success, an error otherwise.
using System;

namespace LolTeam.Core.Rules
{

    public sealed class RuleResult<T>
    {

        public bool IsSuccess { get; }
        public T? Value { get; }
        public RuleError? Error { get; }

        internal RuleResult(bool IsSuccess, T? Value, RuleError? Error)
        {

            this.IsSuccess=IsSuccess;
            this.Value=Value;
            this.Error=Error;

        }// Use RuleResults.GetSuccess or RuleResults.GetFailure.

    }

}
