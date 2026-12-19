using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Shared.Validation
{
    public class AllowedValuesIgnoreCaseAttribute : ValidationAttribute
    {
        private readonly string[] _allowedValues;

        public AllowedValuesIgnoreCaseAttribute(params string[] allowedValues)
        {
            _allowedValues = allowedValues;
        }

        public override bool IsValid(object? value)
        {
            if (value == null)
                return false;

            return _allowedValues.Contains(
                value.ToString(),
                StringComparer.OrdinalIgnoreCase);
        }
    }
}