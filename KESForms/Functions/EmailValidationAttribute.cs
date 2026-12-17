using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace KESForms.Functions
{
    public class EmailValidationAttribute : ValidationAttribute
    {
        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value.ToString().Contains(@"@kes.hants.sch.uk") | value.ToString().Contains(@"@holroydhowe.com") | value.ToString().Contains(@"@ionos") | value.ToString().Contains(@"@isams") | value.ToString().Contains(@"kes.school") | value.ToString().Contains(@"kes-prep.school") | value.ToString().Contains(@"@princesmeadschool.org.uk"))
            {
                return ValidationResult.Success;
            }

            var msg = "Please use a KES, Prep, PM or Holroyd Howe email address.";
            return new ValidationResult(msg);
        }
    }
}