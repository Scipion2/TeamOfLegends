// Creates rule results (kept apart from RuleResult<T> because a generic type should not hold static factories).
using System;

namespace LolTeam.Core.Rules
{

    public static class RuleResults
    {

        public static RuleResult<T> GetSuccess<T>(T Value)
        {

            return new RuleResult<T>(true, Value, null);

        }// The rule accepted the operation.

        public static RuleResult<T> GetFailure<T>(RuleError Error)
        {

            return new RuleResult<T>(false, default, Error);

        }// The rule refused the operation.

    }

}
