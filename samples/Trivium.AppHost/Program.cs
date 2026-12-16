using Projects;

var builder = DistributedApplication.CreateBuilder(args);

var db = builder.AddPostgres("postgres")
    .AddDatabase("trivium");

var redis = builder.AddRedis("redis");

// Each sample owns its schema and infrastructure reference; the same Postgres project applies its migration and exits.
var migration = builder.AddProject<Trivium_Sample_Postgres>("postgres-sample-migrate")
    .WithArgs("--migrate")
    .WithReference(db)
    .WaitFor(db);

builder.AddProject<Trivium_Sample_Postgres>("postgres-sample")
    .WithReference(db)
    .WaitForCompletion(migration);

builder.AddProject<Trivium_Sample_Redis>("redis-sample")
    .WithReference(redis)
    .WaitFor(redis);

builder.Build().Run();
