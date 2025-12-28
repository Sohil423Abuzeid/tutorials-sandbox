using Hangfire;
namespace sandbox_code.Services
{
    public class hangFireTests_ct
    {
        public async Task shulde()
        {
            test();
            BackgroundJob.Schedule(()=>test(),TimeSpan.FromSeconds(10));
            BackgroundJob.Schedule(() => test(), TimeSpan.FromMinutes(10));

        }
        public async Task redoit()
        {
            test();
            RecurringJob.AddOrUpdate(() => test(), Cron.Minutely);

        }
        public  async Task test ()
        {
            Console.WriteLine(DateTime.Now);
        }
    }
}
