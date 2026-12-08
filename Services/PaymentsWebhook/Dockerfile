# Supported .NET 10 LTS; tags plus immutable multi-architecture manifest digests.
# Refresh both pins together during security maintenance and rerun CI smoke tests.
FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble@sha256:cf3f65c82e25016f002204a1940137934f5a368b4fa7084b6b744b08a4832eff AS build
WORKDIR /src
COPY PaymentsWebhook.csproj ./
RUN dotnet restore PaymentsWebhook.csproj
COPY *.cs ./
RUN dotnet publish PaymentsWebhook.csproj --configuration Release --no-restore --output /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.15-noble-chiseled@sha256:9ff147edbb811d8943cef69d05ede5b54f1420e90e3485e2a09150b7ebc0a832
WORKDIR /app
COPY --from=build /out ./
ENV ASPNETCORE_HTTP_PORTS=8080 DOTNET_EnableDiagnostics=0
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "PaymentsWebhook.dll"]
