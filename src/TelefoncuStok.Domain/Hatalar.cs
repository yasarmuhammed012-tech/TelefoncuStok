namespace TelefoncuStok.Domain;

// Kullaniciya gosterilebilecek dogrulama ve is kurali hatalari.
// Arayuzler (masaustu ve web) yalnizca bu iki hatayi mesaj olarak gosterir.
public class IsKuraliHatasi(string mesaj) : Exception(mesaj);

public class YetkisizErisimHatasi(string mesaj = "Bu işlem için yetkiniz yok.") : Exception(mesaj);
