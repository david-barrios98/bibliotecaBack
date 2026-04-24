namespace Api.Extensions
{
    public static class ApplicationBuilderExtensions
    {
        public static WebApplication UsePresentation(this WebApplication app)
        {
            app.UseCustomMiddleware();

            if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("QA"))
            {
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/v1/swagger.json", "API V1");
                    options.ConfigObject.PersistAuthorization = true;
                });
            }

            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            app.MapHealthChecksFeature();

            return app;
        }
    }
}