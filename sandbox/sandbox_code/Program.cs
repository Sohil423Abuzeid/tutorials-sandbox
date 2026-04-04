
using Microsoft.EntityFrameworkCore;
using Hangfire;

using Hangfire.SqlServer;
using sandbox_code.Services;

namespace sandbox_code
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            
            builder.Services.AddControllers();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Services.AddTransient<hangFireTests_ct>();
            builder.Services.AddScoped<oneforallsrttests>();
            builder.Services.AddTransient<ChatGPTService>();
            builder.Services.AddSignalR();
            builder.Services.AddHttpClient();

            builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("test")));

            //hangfire
            builder.Services.AddHangfire(configuration =>
            configuration.UseSqlServerStorage(builder.Configuration.GetConnectionString("test")));
            builder.Services.AddHangfireServer();

            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy =>
                {
                    policy
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials()
                        .SetIsOriginAllowed(_ => true); // allow any origin
                });
            });

            var app = builder.Build();

            app.UseCors();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            
            //hangfire
            app.UseHangfireDashboard();
            
            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.MapHub<chatHub>("/chat");
            
            app.MapControllers();

            app.Run();
        }
    }
}
