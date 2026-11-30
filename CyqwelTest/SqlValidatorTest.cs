using Cyqwel.Validation;
using System;
using System.Collections.Generic;
using System.Text;

namespace CyqwelTest
{
    public class SqlValidatorTest
    {
        public void Test1()
        {
            var result = SqlValidator.Validate(
                "SELECT id, name FROM users WHERE id > 0 ORDER BY name LIMIT 10");

            Console.WriteLine("IsValid: " +     result.IsValid);
            Console.WriteLine("Diagnostics: " + string.Join(", ", result.Diagnostics));
        }

        public void Test2()
        {
            var result = SqlValidator.Validate("SELECT 1 +");

            Console.WriteLine("IsValid: " + result.IsValid);

            var diagnostic = result.Diagnostics.FirstOrDefault();
            Console.WriteLine("Diagnostic: " + diagnostic?.ToString());
            Console.WriteLine("Code: " + diagnostic?.Code);
            Console.WriteLine("Severity: " + diagnostic?.Severity);
            Console.WriteLine("Location: " + diagnostic?.Location);
            if (diagnostic?.Location != null)
            {
                Console.WriteLine("Span Start: " + diagnostic.Location.Span.Start);
                Console.WriteLine("Line: " + diagnostic.Location.Line);
                Console.WriteLine("Column: " + diagnostic.Location.Column);
            }
        }

        public void Test3()
        {
            // StrictSyntax
            var result = SqlValidator.Validate(
                "SELECT name, FROM employees",
                options: new SqlValidationOptions { StrictSyntax = true });

            Console.WriteLine("IsValid: " + result.IsValid);

            var diagnostic = result.Diagnostics.FirstOrDefault();
            Console.WriteLine("Diagnostic: " + diagnostic?.ToString());
            Console.WriteLine("Code: " + diagnostic?.Code);
            Console.WriteLine("Severity: " + diagnostic?.Severity);
            Console.WriteLine("Location: " + diagnostic?.Location);
            if (diagnostic?.Location != null)
            {
                Console.WriteLine("Span Start: " + diagnostic.Location.Span.Start);
                Console.WriteLine("Line: " + diagnostic.Location.Line);
                Console.WriteLine("Column: " + diagnostic.Location.Column);
            }

            // Not StrictSyntax
            result = SqlValidator.Validate("SELECT name, FROM employees");

            Console.WriteLine("IsValid: " + result.IsValid);
        }


        public void Test4()
        {
            var result = SqlValidator.Validate(
                "SELECT *, FROM employees",
                options: new SqlValidationOptions
                {
                    StrictSyntax = true,
                    Semantic = true,
                });

            Console.WriteLine("IsValid: " + result.IsValid);

            foreach (var diagnostic in result.Diagnostics)
            {
                Console.WriteLine("Diagnostic: " + diagnostic?.ToString());
                Console.WriteLine("Code: " + diagnostic?.Code);
                Console.WriteLine("Severity: " + diagnostic?.Severity);
                Console.WriteLine("Location: " + diagnostic?.Location);
                if (diagnostic?.Location != null)
                {
                    Console.WriteLine("Span Start: " + diagnostic.Location.Span.Start);
                    Console.WriteLine("Line: " + diagnostic.Location.Line);
                    Console.WriteLine("Column: " + diagnostic.Location.Column);
                }
            }
        }


    }
}
