plugins {
    alias(libs.plugins.android.library)
    alias(libs.plugins.jetbrains.kotlin.android)
}

android {
    namespace = "com.i3store.triposlib"
    compileSdk = 35

    packagingOptions {
        resources.excludes.addAll(arrayOf("META-INF/LICENSE",
            "META-INF/NOTICE","META-INF/DEPENDENCIES","androidx/annotation/AnimRes.class",
            "androidx/annotation/AnyRes.class","androidx/annotation/AttrRes.class","androidx/annotation/AnimatorRes.class",
            "android/support/v4/app/INotificationSideChannel\$Default.class",
            "android/support/v4/app/INotificationSideChannel\$Stub\$Proxy.class"
            ))
    }

    defaultConfig {
//        applicationId = "com.i3store.triposlib"
        minSdk = 29
        targetSdk = 35
        testInstrumentationRunner = "androidx.test.runner.AndroidJUnitRunner"
    }

    buildTypes {
        release {
            isMinifyEnabled = false
            proguardFiles(
                getDefaultProguardFile("proguard-android-optimize.txt"),
                "proguard-rules.pro"
            )
        }
    }
    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_1_8
        targetCompatibility = JavaVersion.VERSION_1_8
    }
    kotlinOptions {
        jvmTarget = "1.8"
    }
}
// Create configuration for copyDependencies
configurations {
    create("copyDependencies")
}

// Copy dependencies for binding library
project.afterEvaluate {
    tasks.register("copyDeps",Copy::class) {
        from(configurations["copyDependencies"], "libs")
        into("${buildDir}/outputs/deps")
    }
    tasks.named("preBuild") { finalizedBy("copyDeps") }
}


dependencies {
    api(project(":roamreader"))
    api(project(":triposmobilesdk"))
    implementation(libs.realm)
    implementation(libs.androidx.core.ktx)
    implementation(libs.androidx.appcompat)
    implementation(libs.material)
    testImplementation(libs.junit)
    androidTestImplementation(libs.androidx.junit)
    androidTestImplementation(libs.androidx.espresso.core)

    implementation(libs.commons.compress)
    implementation(libs.androidx.work.runtime.ktx)
    implementation(libs.converter.gson)
    implementation(libs.retrofit)
    implementation(libs.okhttp.tls)
    implementation(libs.logging.interceptor)
    implementation(libs.simple.xml)
    implementation(libs.log4j.core)
    implementation(libs.log4j.api)
    implementation(libs.gson)
    implementation(libs.commons.io)
    implementation(libs.dagger)
    implementation(libs.commons.lang3)
    implementation(libs.commons.validator)
    implementation(libs.realm.android.library)
    implementation(libs.relinker)
    implementation(libs.jsr305)

    // "copyDependencies"("name:'ux-server-release-22.01.01.01-0004, ext:'aar'")
    "copyDependencies"(libs.commons.compress)
    "copyDependencies"(libs.androidx.work.runtime.ktx)
    "copyDependencies"(libs.converter.gson)
    "copyDependencies"(libs.retrofit)
    "copyDependencies"(libs.okhttp.tls)
    "copyDependencies"(libs.logging.interceptor)
    "copyDependencies"(libs.simple.xml)
    "copyDependencies"(libs.log4j.core)
    "copyDependencies"(libs.log4j.api)
    "copyDependencies"(libs.gson)
    "copyDependencies"(libs.commons.io)
    "copyDependencies"(libs.dagger)
    "copyDependencies"(libs.commons.lang3)
    "copyDependencies"(libs.commons.validator)
    "copyDependencies"(libs.realm.android.library)
    "copyDependencies"(libs.relinker)
    "copyDependencies"(libs.jsr305)
}

