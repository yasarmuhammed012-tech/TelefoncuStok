using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.EntityFrameworkCore;
using TelefoncuStok.Business;
using TelefoncuStok.Data;
using TelefoncuStok.Domain;
using TelefoncuStok.Web;

// [KH-01] Tarayici surumu: veriler tarayicinin belleginde tutulur, sayfa yenilenince demo verilere doner.
// Is kurallari ve veri erisimi masaustu surumuyle AYNI katmanlardan (Business, Data) gelir.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

ParolaHasleyici.Tekrar = 2_000; // tarayicida yavas oldugu icin (yalnizca demo)

var db = new StokDbContext(new DbContextOptionsBuilder<StokDbContext>()
    .UseInMemoryDatabase("stok")
    .Options);
var saat = TimeProvider.System;
Demo.Tohumla(db, saat);

builder.Services.AddSingleton(new Servisler(db, saat));
builder.Services.AddSingleton(new Sepet()); // [KH-11a] musterinin sepeti (bu sekmede)
builder.Services.AddSingleton(new Favoriler()); // [KH-16c] begenilen urunler (bu sekmede)

await builder.Build().RunAsync();
