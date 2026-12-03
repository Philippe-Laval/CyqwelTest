using Cyqwel.Dialects;
using Cyqwel.Generation;
using Cyqwel.Parsing;
using System;
using System.Collections.Generic;
using System.Text;

namespace CyqwelTest;

public static class SqlPrettyFormatter
{
    public static string FormatOnMultipleLines(string sql,
        SqlDialect? sqlDialect = null,
        bool uppercaseKeywords = false,
        FunctionNameCase functionNameCase = FunctionNameCase.Lower,
        int indentSize = 2)
    {
        var options = new SqlGenerationOptions { 
            PrettyPrint = true, 
            IndentSize = indentSize,
            UppercaseKeywords = uppercaseKeywords,
            FunctionNameCase = functionNameCase
        };
        var formatted = SqlParser.Parse(sql, sqlDialect).ToSql(sqlDialect, options: options);
        return formatted;
    }

    public static string FormatOnSingleLine(string sql,
        SqlDialect? sqlDialect = null,
        bool uppercaseKeywords = false,
        FunctionNameCase functionNameCase = FunctionNameCase.Lower,
        int indentSize = 2)
    {
        var options = new SqlGenerationOptions
        {
            PrettyPrint = false,
            IndentSize = indentSize,
            UppercaseKeywords = uppercaseKeywords,
            FunctionNameCase = functionNameCase
        };
        var formatted = SqlParser.Parse(sql, sqlDialect).ToSql(sqlDialect, options: options);
        return formatted;
    }
}
