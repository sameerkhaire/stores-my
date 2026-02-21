using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.PowerBi
{
    /// <summary>
    /// Main configuration object that represents a single filter
    /// to be applied on a Power BI report.
    /// </summary>
    public class PowerBiFilterConfig
    {
        /// <summary>
        /// Filter type.
        /// Expected values:
        /// - "basic" → Maps to Power BI Basic Filter schema
        /// - "advanced" → Maps to Power BI Advanced Filter schema
        /// </summary>
        public string Type { get; set; }

        /// <summary>
        /// Name of the table in Power BI dataset on which filter should be applied.
        /// Example: "Terminal", "Location", "Sales", "Event".
        /// </summary>
        public string Table { get; set; }

        /// <summary>
        /// Name of the column inside the table on which the filter acts.
        /// Example: "TenantId", "Amount", "Status".
        /// </summary>
        public string Column { get; set; }

        /// <summary>
        /// Operator for Basic Filters only.
        /// Examples of valid operators:
        /// - "In"
        /// - "NotIn"
        /// - "Equals"
        /// - "GreaterThan"
        /// - "LessThan"
        /// - "Between"
        /// - "Contains", "DoesNotContain"
        /// Only used when Type = "basic".
        /// </summary>
        public string Operator { get; set; }

        /// <summary>
        /// Logical operator for Advanced Filters.
        /// Expected values:
        /// - "And" → All conditions must match
        /// - "Or" → Any condition can match
        /// Only used when Type = "advanced".
        /// </summary>
        public string LogicalOperator { get; set; }

        /// <summary>
        /// List of values used in Basic Filters.
        /// Example: ["T001", "T002"], or ["Completed"]
        /// Only used when Type = "basic".
        /// </summary>
        public List<string> Values { get; set; }

        /// <summary>
        /// List of advanced filter conditions.
        /// Each condition contains an operator and a value.
        /// Only used when Type = "advanced".
        /// Example:
        ///   new List<AdvancedCondition>
        ///   {
        ///       new AdvancedCondition { Operator = "GreaterThan", Value = 100 },
        ///       new AdvancedCondition { Operator = "LessThan", Value = 500 }
        ///   }
        /// </summary>
        public List<AdvancedCondition> Conditions { get; set; }
    }

    /// <summary>
    /// Represents one condition inside an Advanced Filter.
    /// </summary>
    public class AdvancedCondition
    {
        /// <summary>
        /// Operator for the condition.
        /// Expected values:
        /// - "Equals"
        /// - "GreaterThan"
        /// - "GreaterThanOrEqual"
        /// - "LessThan"
        /// - "LessThanOrEqual"
        /// - "Contains"
        /// - "StartsWith", etc.
        /// </summary>
        public string Operator { get; set; }

        /// <summary>
        /// Value for the condition.
        /// Can be string, number, or date (sent as string).
        /// Examples:
        /// - 100
        /// - "Completed"
        /// - "2024-01-01" (for date filtering)
        /// </summary>
        public object Value { get; set; }
    }
}

