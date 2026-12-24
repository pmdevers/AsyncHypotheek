import { createApp } from "vue"
import App from "./App.vue"
import { installAuthGuard } from "./features/auth/guard"
import { i18n } from "./i18n"
import { provideSession, session } from "./lib/session"
import { router } from "./router"
import "./style.css"

installAuthGuard(router, session)
const app = createApp(App).use(router).use(i18n)
provideSession(app)
app.mount("#app")
