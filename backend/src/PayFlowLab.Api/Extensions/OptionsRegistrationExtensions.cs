using Microsoft.Extensions.Options;

namespace PayFlowLab.Api.Extensions;

public static class OptionsRegistrationExtensions
{
    /// <summary>
    /// Binds <typeparamref name="TOptions"/> from a configuration section, validates it at startup and
    /// also registers the bound instance directly so that Application/Infrastructure services can depend on
    /// the plain options class without referencing Microsoft.Extensions.Options.
    /// </summary>
    public static IServiceCollection AddValidatedOptions<TOptions>(
        this IServiceCollection services,
        string sectionName,
        Func<TOptions, IReadOnlyList<string>> validate)
        where TOptions : class
    {
        services.AddOptions<TOptions>()
            .BindConfiguration(sectionName)
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<TOptions>>(new DetailedValidator<TOptions>(validate));
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<TOptions>>().Value);

        return services;
    }

    private sealed class DetailedValidator<TOptions>(Func<TOptions, IReadOnlyList<string>> validate)
        : IValidateOptions<TOptions>
        where TOptions : class
    {
        public ValidateOptionsResult Validate(string? name, TOptions options)
        {
            var problems = validate(options);
            return problems.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problems);
        }
    }
}
