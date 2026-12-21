FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY . .
RUN dotnet publish src/Client/InvestAdvisor.Client.csproj --configuration Release --output /publish/client
RUN dotnet publish src/Server/InvestAdvisor.Server.csproj --configuration Release --output /publish/server
RUN mkdir -p /publish/server/wwwroot \
    && cp -a /publish/client/wwwroot/. /publish/server/wwwroot/

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /publish/server .
ENTRYPOINT ["dotnet", "InvestAdvisor.Server.dll"]
