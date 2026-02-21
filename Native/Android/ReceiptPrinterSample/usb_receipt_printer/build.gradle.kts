plugins {
    alias(libs.plugins.android.library)
    alias(libs.plugins.kotlin.android)
}

android {
    namespace = "com.i3store.usb_receipt_printer"
    compileSdk = 35

    defaultConfig {
        minSdk = 29

        testInstrumentationRunner = "androidx.test.runner.AndroidJUnitRunner"
        consumerProguardFiles("consumer-rules.pro")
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
        sourceCompatibility = JavaVersion.VERSION_11
        targetCompatibility = JavaVersion.VERSION_11
    }
    kotlinOptions {
        jvmTarget = "11"
    }
}

// Create configuration for copyDependencies
//configurations {
//    create("copyDependencies")
//}
//
//// Copy dependencies for binding library
//project.afterEvaluate {
//    tasks.register("copyDeps",Copy::class) {
//        from(configurations["copyDependencies"], "libs")
//        into("${layout.buildDirectory}/outputs/deps")
//    }
//    tasks.named("preBuild") { finalizedBy("copyDeps") }
//}

dependencies {
    implementation(libs.androidx.core.ktx)
    implementation(libs.androidx.appcompat)
    implementation(libs.material)
    testImplementation(libs.junit)
    androidTestImplementation(libs.androidx.junit)
    androidTestImplementation(libs.androidx.espresso.core)

    api(fileTree(mapOf("dir" to "libs", "include" to listOf("*.jar"))))
}