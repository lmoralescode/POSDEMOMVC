# POSDEMOMVC
Sistema de punto de ventas en MVC

Administrador:
dotnet user-secrets set "Admin:NombreCompleto" "Administrador Principal" --project "C:\Users\sd-19\Documents\GitHub\POSDEMOMVC\POSMVCDEMO\POSMVCDEMO\POSMVCDEMO.csproj"

Correo:
dotnet user-secrets set "Admin:Email" "admin@tudominio.com" --project "C:\Users\sd-19\Documents\GitHub\POSDEMOMVC\POSMVCDEMO\POSMVCDEMO\POSMVCDEMO.csproj"

Clave:
dotnet user-secrets set "Admin:Password" "TU-CONTRASEÑA-SEGURA" --project "C:\Users\sd-19\Documents\GitHub\POSDEMOMVC\POSMVCDEMO\POSMVCDEMO\POSMVCDEMO.csproj"

======= Muestra las claves del sistema & correo ===========
dotnet user-secrets list --project "C:\Users\sd-19\Documents\GitHub\POSDEMOMVC\POSMVCDEMO\POSMVCDEMO\POSMVCDEMO.csproj"

======= user actual con pass | Admin =========
PM> dotnet user-secrets list --project "C:\Users\sd-19\Documents\GitHub\POSDEMOMVC\POSMVCDEMO\POSMVCDEMO\POSMVCDEMO.csproj"
Admin:Password = Lmorales@@**25
Admin:Email = lmorales@gmail.com
PM> 
dotnet user-secrets set "Admin:Password" "Lmorales@@**25" --project "C:\Users\sd-19\Documents\GitHub\POSDEMOMVC\POSMVCDEMO\POSMVCDEMO\POSMVCDEMO.csproj"