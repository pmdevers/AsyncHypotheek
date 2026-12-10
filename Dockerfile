FROM p-nexus-3.development.nl.eu.abnamro.com:18445/selenium/node-chrome:151.0 AS chrome-source

FROM p-nexus-3.development.nl.eu.abnamro.com:18445/cph01/base/aspnet:10.0

COPY --from=chrome-source /usr/bin/google-chrome /usr/bin/google-chrome
COPY --from=chrome-source /opt/google/chrome /opt/google/chrome

# Install the shared libraries needed by the copied Chrome binary.
# hadolint ignore=DL3008
RUN apt-get update \
	&& apt-get install -y --no-install-recommends \
		ca-certificates \
		fonts-liberation \
		libasound2t64 \
		libatk1.0-0 \
		libatk-bridge2.0-0 \
		libcairo2 \
		libcups2 \
		libdbus-1-3 \
		libdrm2 \
		libgbm1 \
		libglib2.0-0 \
		libgtk-3-0 \
		libnspr4 \
		libnss3 \
		libpango-1.0-0 \
		libpangocairo-1.0-0 \
		libvulkan1 \
		libx11-6 \
		libx11-xcb1 \
		libxcb1 \
		libxcomposite1 \
		libxcursor1 \
		libxdamage1 \
		libxext6 \
		libxfixes3 \
		libxkbcommon0 \
		libxrandr2 \
		libxrender1 \
		libxshmfence1 \
		libxss1 \
		libxtst6 \
		xdg-utils \
	&& apt-get clean \
	&& rm -rf /var/lib/apt/lists/*

ENV CHROME_BIN=/usr/bin/google-chrome
ENV HOME=/tmp
ENV XDG_CONFIG_HOME=/tmp/.config
ENV XDG_CACHE_HOME=/tmp/.cache

# Required labels
ARG OCI_VERSION="0.1.0"
ARG OCI_AUTHORS="ABN AMRO"
ARG OCI_CREATED="1970-01-01T00:00:00Z"
ARG OCI_TITLE="PdfService"
ARG OCI_REVISION="unknown"
ARG OCI_DESCRIPTION="PDF generation service"

LABEL com.abnamro.appid="pdf"
LABEL com.abnamro.oarid="aab.sys.017643"
LABEL org.opencontainers.image.vendor="ABN AMRO"
LABEL org.opencontainers.image.licenses="Proprietary"
LABEL org.opencontainers.image.url="https://dev.azure.com/cbsp-abnamro/GRD0001019/_git/haas1-pdf"
LABEL org.opencontainers.image.version="$OCI_VERSION"
LABEL org.opencontainers.image.authors="$OCI_AUTHORS"
LABEL org.opencontainers.image.created="$OCI_CREATED"
LABEL org.opencontainers.image.title="$OCI_TITLE"
LABEL org.opencontainers.image.revision="$OCI_REVISION"
LABEL org.opencontainers.image.description="$OCI_DESCRIPTION"
LABEL org.opencontainers.image.source="https://dev.azure.com/cbsp-abnamro/GRD0001019"
LABEL org.opencontainers.image.documentation="https://dev.azure.com/cbsp-abnamro/GRD0001019/_wiki"

# Create app directory
WORKDIR /app
EXPOSE 8080

COPY . .

# hadolint ignore=DL3066 # Non-numeric user-id may not be resolvable by host system -  $APP_UID is correct
USER $APP_UID

ENTRYPOINT ["dotnet", "PdfService.dll"]
